using System.Security.Cryptography;
using System.Text.Json;

using FluentAssertions;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class Fnd156StatefulAuthorizationPromotionPinTests
{
    private static readonly string PinPath = Path.Combine(
        FindRepoRoot(),
        "scripts",
        "assurance",
        "regression-evidence",
        "fnd156-stateful-authorization-pin.json");

    private static readonly string FixturePath = Path.Combine(
        FindRepoRoot(),
        "tests",
        "assurance",
        "fnd156",
        "symbolic-worlds.json");

    [Fact]
    public void Hosted_promotion_pin_matches_symbolic_suite_fixture_hash()
    {
        using JsonDocument pin = JsonDocument.Parse(File.ReadAllText(PinPath));

        string expectedPath = pin.RootElement.GetProperty("suitePath").GetString() ?? string.Empty;
        string pinnedHash = pin.RootElement.GetProperty("suiteSha256").GetString() ?? string.Empty;

        Path.Combine(FindRepoRoot(), expectedPath).Should().Be(FixturePath);

        byte[] bytes = File.ReadAllBytes(FixturePath);
        string actualHash = Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

        actualHash.Should().Be(pinnedHash);
        pin.RootElement.GetProperty("promotionAuthorized").GetBoolean().Should().BeFalse();
        pin.RootElement.GetProperty("scope").GetString().Should().Be("fnd156-synthetic-authorization");
    }

    private static string FindRepoRoot()
    {
        DirectoryInfo? directory = new(Directory.GetCurrentDirectory());

        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "ArchLucid.sln")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new InvalidOperationException("Repository root not found.");
    }
}
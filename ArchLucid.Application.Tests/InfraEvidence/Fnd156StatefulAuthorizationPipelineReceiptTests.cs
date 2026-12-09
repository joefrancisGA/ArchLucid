using System.Security.Cryptography;
using System.Text.Json;

using ArchLucid.Application.InfraEvidence;
using ArchLucid.Contracts.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class Fnd156StatefulAuthorizationPipelineReceiptTests
{
    private const string ReleaseSha = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";

    private static readonly string FixturePath = Path.Combine(
        FindRepoRoot(),
        "tests",
        "assurance",
        "fnd156",
        "symbolic-worlds.json");

    [Fact]
    public void Produce_ArchLucid_full_receipt_matches_reviewed_fixture_for_seed_worlds()
    {
        byte[] bytes = File.ReadAllBytes(FixturePath);
        string suiteSha256 = Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

        using JsonDocument document = JsonDocument.Parse(bytes);
        JsonElement root = document.RootElement;

        Fnd156StatefulAuthorizationPipelineReceipt receipt = Fnd156StatefulAuthorizationPipeline.Produce(
            root,
            suiteSha256,
            ReleaseSha,
            product: "ArchLucid",
            mode: "full");

        receipt.PromotionAuthorized.Should().BeFalse();
        receipt.SchemaVersion.Should().Be(1);
        receipt.Scope.Should().Be(Fnd156StatefulAuthorizationPipelineReceipt.ScopeValue);

        AssertFrameMatchesExpected(root, receipt, "incompatible-identity", "all-hops-individually-confirmed");
        AssertFrameMatchesExpected(root, receipt, "verified-handoff", "known-handoff");
    }

    private static void AssertFrameMatchesExpected(
        JsonElement suiteRoot,
        Fnd156StatefulAuthorizationPipelineReceipt receipt,
        string worldId,
        string frameId)
    {
        JsonElement world = suiteRoot.GetProperty("worlds").EnumerateArray()
            .First(element => element.GetProperty("id").GetString() == worldId);

        JsonElement expectedFrame = world.GetProperty("frames").EnumerateArray()
            .First(element => element.GetProperty("id").GetString() == frameId);

        JsonElement expected = expectedFrame.GetProperty("expected");

        Fnd156StatefulAuthorizationFrameReceipt actual = receipt.Worlds
            .Single(worldReceipt => worldReceipt.WorldId == worldId)
            .Frames.Single(frameReceipt => frameReceipt.Id == frameId);

        actual.Status.Should().Be(expected.GetProperty("status").GetString());
        actual.Reason.Should().Be(expected.GetProperty("reason").GetString());
        actual.Gate.Should().Be(expected.GetProperty("gate").GetString());
        actual.ExpandedStates.Should().BeGreaterThan(0);

        if (expected.GetProperty("status").GetString() == "feasible")
        {
            actual.Witness.Should().NotBeEmpty();
        }
        else
        {
            actual.Witness.Should().BeEmpty();
        }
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
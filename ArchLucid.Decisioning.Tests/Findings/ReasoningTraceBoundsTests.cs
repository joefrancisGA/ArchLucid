using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

using ArchLucid.Decisioning.Findings;

using FluentAssertions;

namespace ArchLucid.Decisioning.Tests.Findings;

[Trait("Category", "Unit")]
public sealed class ReasoningTraceBoundsTests
{
    [Fact]
    public void Normalize_returns_null_for_blank()
    {
        (string? stored, string? digest) = ReasoningTraceBounds.Normalize("   ");

        stored.Should().BeNull();
        digest.Should().BeNull();
    }

    [Theory]
    [InlineData(1, " tail", false)]
    [InlineData(2, " tail", true)]
    [InlineData(2, "", true)]
    public void Normalize_keeps_only_complete_unicode_characters(
        int remainingCodeUnits,
        string suffix,
        bool includeSupplementaryCharacter)
    {
        string prefix = new('r', ReasoningTraceBounds.MaxStoredCharacters - remainingCodeUnits);
        const string supplementaryCharacter = "\U0001F680";
        string fullTrace = prefix + supplementaryCharacter + suffix;
        string expectedTrace = includeSupplementaryCharacter ? prefix + supplementaryCharacter : prefix;

        (string? stored, string? digest) = ReasoningTraceBounds.Normalize($" {fullTrace} ");

        string json = JsonSerializer.Serialize(stored);
        JsonSerializer.Deserialize<string>(json).Should().Be(expectedTrace);
        stored.Should().Be(expectedTrace);
        string? expectedDigest = fullTrace.Length > ReasoningTraceBounds.MaxStoredCharacters
            ? Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(fullTrace)))
            : null;
        digest.Should().Be(expectedDigest);
    }

    [Fact]
    public void Normalize_truncates_and_hashes_when_over_limit()
    {
        string longTrace = new('r', ReasoningTraceBounds.MaxStoredCharacters + 50);

        (string? stored, string? digest) = ReasoningTraceBounds.Normalize(longTrace);

        stored.Should().HaveLength(ReasoningTraceBounds.MaxStoredCharacters);
        digest.Should().NotBeNullOrWhiteSpace();
        digest.Should().HaveLength(64);
    }
}

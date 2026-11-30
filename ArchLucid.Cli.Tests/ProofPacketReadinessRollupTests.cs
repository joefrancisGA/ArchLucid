using System.Text.Json;

using ArchLucid.Cli.Commands;

namespace ArchLucid.Cli.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class ProofPacketReadinessRollupTests
{
    [Theory]
    [InlineData("WARN", "PASS", "PASS", false, true, "WARN")]
    [InlineData("PASS", "WARN", "PASS", false, true, "WARN")]
    [InlineData("PASS", "PASS", "WARN", false, true, "WARN")]
    [InlineData("WARN", "HOLD", "PASS", false, true, "HOLD")]
    [InlineData("WARN", "PASS", "PASS", true, true, "HOLD")]
    [InlineData("WARN", "PASS", "PASS", false, false, "HOLD")]
    [InlineData("PASS", "PASS", "PASS", false, true, "READY")]
    public void ResolveProofDisposition_preserves_warnings_and_never_weakens_holds(
        string consistency, string freshness, string explanation, bool demo, bool strict, string expected)
    {
        using JsonDocument deltas = JsonDocument.Parse("{}");

        string actual = PilotProofPacketCommercialReadinessBuilder.ResolveProofDisposition(
            deltas.RootElement, demo, strict, "classified", false, consistency, freshness, explanation);

        Assert.Equal(expected, actual);
    }

    [Theory]
    [InlineData(true, true, "HOLD")]
    [InlineData(false, false, "HOLD")]
    [InlineData(false, true, "PASS")]
    public void Environment_next_action_matches_the_handoff_recommendation(bool demo, bool strict, string expected)
    {
        using JsonDocument json = JsonDocument.Parse(PilotProofPacketEnvironmentBuilder.BuildJson(
            null, "https://api.example.test", "{}", demo, strict));

        Assert.Equal(expected, json.RootElement.GetProperty("nextAction").GetString());
        Assert.Equal(expected == "PASS", json.RootElement.GetProperty("sponsorHandoffRecommended").GetBoolean());
    }
}

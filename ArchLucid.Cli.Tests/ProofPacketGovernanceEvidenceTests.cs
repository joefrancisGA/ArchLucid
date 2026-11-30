using System.Text.Json;

using ArchLucid.Cli.Commands;

namespace ArchLucid.Cli.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class ProofPacketGovernanceEvidenceTests
{
    [Theory]
    [InlineData("{}", true, true)]
    [InlineData("{}", false, false)]
    [InlineData("{\"proofPackageCompleteness\":null}", false, false)]
    [InlineData("{\"proofPackageCompleteness\":{\"agentOutputPilotStrictEvidenceSatisfied\":false}}", true, false)]
    public void Governance_summary_uses_explicit_evidence_or_the_correct_fallback(string deltas, bool pilotStrict, bool expected)
    {
        using JsonDocument json = JsonDocument.Parse(PilotProofPacketGovernanceArtifacts.BuildGovernanceOutcomeSummaryJson(
            "example-run", deltas, pilotStrict));

        Assert.Equal(expected, json.RootElement.GetProperty("agentOutputPilotStrictEvidenceSatisfied").GetBoolean());
    }

    [Theory]
    [InlineData("null")]
    [InlineData("[]")]
    [InlineData("{\"isAvailable\":true,\"governedCount\":1}")]
    public void Governance_summary_does_not_invent_coverage_when_fields_are_unavailable(string coverage)
    {
        using JsonDocument json = JsonDocument.Parse(PilotProofPacketGovernanceArtifacts.BuildGovernanceOutcomeSummaryJson(
            "example-run", "{\"governedFindingCoverage\":" + coverage + "}", true));

        JsonElement summary = json.RootElement.GetProperty("governedFindingCoverage");
        Assert.False(summary.GetProperty("isAvailable").GetBoolean());
        Assert.False(summary.TryGetProperty("governedCount", out _));
    }

    [Theory]
    [InlineData(0, "null", "n/a")]
    [InlineData(4, "0", "0.0%")]
    public void Governance_summary_keeps_real_counts_when_the_percentage_is_nullable(int total, string percentage, string expectedLabel)
    {
        string deltas = $$"""
            {
              "governedFindingCoverage":{
                "isAvailable":true,"totalDecisionGradeCount":{{total}},"totalChecklistCoverageCount":2,
                "governedCount":0,"advisoryCount":{{total}},"withPolicyRuleCount":0,"withEvidenceRefsCount":0,
                "governedPercentage":{{percentage}}
              }
            }
            """;
        using JsonDocument json = JsonDocument.Parse(PilotProofPacketGovernanceArtifacts.BuildGovernanceOutcomeSummaryJson(
            "example-run", deltas, true));

        JsonElement summary = json.RootElement.GetProperty("governedFindingCoverage");
        Assert.True(summary.GetProperty("isAvailable").GetBoolean());
        Assert.Equal(2, summary.GetProperty("totalChecklistCoverageCount").GetInt32());
        Assert.Equal(expectedLabel, summary.GetProperty("governedPercentageLabel").GetString());
    }
}

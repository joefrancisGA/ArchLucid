using ArchLucid.Application.Governance.AgenticAiMcp;
using ArchLucid.Contracts.Manifest;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Governance;

[Trait("Category", "Unit")]
public sealed class AgenticAiMcpGoldenManifestEvidenceHintsProbeTests
{
    [Fact]
    public void SatisfiesAnyHint_true_for_governance_required_controls_path()
    {
        GoldenManifest manifest = new()
        {
            RunId = Guid.NewGuid().ToString("D"),
            SystemName = "hints-demo",
            Governance = new ManifestGovernance
            {
                RequiredControls = ["Immutable tool audit sink"],
            },
        };

        AgenticAiMcpGoldenManifestEvidenceHintsProbe.SatisfiesAnyHint(
            manifest,
            ["governance.RequiredControls"]).Should().BeTrue();
    }

    [Fact]
    public void EvaluateRule_uses_evidenceHints_when_prefix_heuristic_unproven()
    {
        GoldenManifest manifest = new()
        {
            RunId = Guid.NewGuid().ToString("D"),
            SystemName = "hints-demo",
            Metadata = new ManifestMetadata
            {
                DecisionTraceIds = ["trace-session-abc"],
            },
        };

        AgenticAiMcpGoldenManifestRuleProofResult result =
            AgenticAiMcpGoldenManifestRuleProofEvaluator.EvaluateRule(
                "agent-registry-001",
                manifest,
                ["metadata.DecisionTraceIds"]);

        result.Status.Should().Be(AgenticAiMcpGoldenManifestRuleProofStatus.Proven);
        result.Reason.Should().Contain("evidenceHints");
    }
}
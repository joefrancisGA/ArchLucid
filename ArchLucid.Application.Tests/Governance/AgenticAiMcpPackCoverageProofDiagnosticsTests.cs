using ArchLucid.Application.Governance;
using ArchLucid.Application.Governance.AgenticAiMcp;
using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Governance.Resolution;
using ArchLucid.Contracts.Manifest;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Governance;

[Trait("Category", "Unit")]
public sealed class AgenticAiMcpPackCoverageProofDiagnosticsTests
{
    [Fact]
    public void Evaluate_includes_unproven_manifest_rule_summaries()
    {
        string scopeJson = ExecutedEffectiveGovernanceSnapshotJson.Serialize(new ExecutedEffectiveGovernanceSnapshotDescriptor
        {
            PackAssignments =
            [
                new CommittedGovernancePackAssignmentSnapshot
                {
                    PolicyPackId = Guid.NewGuid(),
                    PolicyPackVersion = "1.1.0",
                    ComplianceRuleKeys = ["agent-registry-001"],
                },
            ],
        });

        PolicyPackCoverageProofResult proof = PolicyPackCoverageProofEvaluator.Evaluate(
            scopeJson,
            findings: [],
            options: new PolicyPackCoverageProofOptions
            {
                ExecuteGoldenManifest = new GoldenManifest
                {
                    RunId = Guid.NewGuid().ToString("D"),
                    SystemName = "empty",
                },
            });

        proof.UnprovenAssignmentCount.Should().Be(1);
        proof.UnprovenAgentRuleSummaries.Should().ContainSingle(summary =>
            summary.Contains("agent-registry-001", StringComparison.Ordinal)
            && summary.Contains("GPI manifest", StringComparison.Ordinal));

        proof.UnprovenAgentRules.Should().ContainSingle(row =>
            row.RuleId == "agent-registry-001"
            && row.ProofKind == "GPI manifest");
    }

    [Fact]
    public void HasToolLikeRelationship_true_for_invokes_tool_edge()
    {
        GoldenManifest manifest = new()
        {
            RunId = Guid.NewGuid().ToString("D"),
            SystemName = "tool-edge",
            Relationships =
            [
                new ManifestRelationship
                {
                    SourceId = "orch",
                    TargetId = "mcp",
                    RelationshipType = RelationshipType.InvokesTool,
                },
            ],
        };

        AgenticAiMcpGoldenManifestSurface.HasToolLikeRelationship(manifest).Should().BeTrue();
    }

    [Fact]
    public void FormatChecklistDetail_truncates_long_rule_lists()
    {
        List<string> many =
        [
            "agent-a (GPI): one",
            "agent-b (GPI): two",
            "agent-c (GPI): three",
            "agent-d (GPI): four",
            "agent-e (GPI): five",
            "agent-f (GPI): six",
        ];

        string detail = AgenticAiMcpPackCoverageProofDiagnostics.FormatChecklistDetail(1, many);

        detail.Should().Contain("and 1 more rule(s)");
        detail.Should().NotContain("agent-f");
        detail.Should().Contain("policyPackCoverageProof.unprovenAgentRules");
    }
}
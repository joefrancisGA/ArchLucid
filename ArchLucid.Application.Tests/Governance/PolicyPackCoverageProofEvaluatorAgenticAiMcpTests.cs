using ArchLucid.Application.Governance;
using ArchLucid.Application.Governance.AgenticAiMcp;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Governance.Resolution;
using ArchLucid.Contracts.Manifest;
using ArchLucid.Core.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Governance;

[Trait("Category", "Unit")]
public sealed class PolicyPackCoverageProofEvaluatorAgenticAiMcpTests
{
    [Fact]
    public void Evaluate_counts_agentic_assignment_unproven_when_path_backed_rules_lack_cited_paths()
    {
        ExecutedEffectiveGovernanceSnapshotDescriptor descriptor = new()
        {
            PackAssignments =
            [
                new CommittedGovernancePackAssignmentSnapshot
                {
                    PolicyPackId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
                    PolicyPackVersion = "1.1.0",
                    ComplianceRuleKeys = ["agent-blast-001", "agent-registry-001"],
                },
            ],
        };

        string scopeJson = ExecutedEffectiveGovernanceSnapshotJson.Serialize(descriptor);

        PolicyPackCoverageProofResult proof = PolicyPackCoverageProofEvaluator.Evaluate(
            scopeJson,
            findings: [],
            options: new PolicyPackCoverageProofOptions());

        proof.UnprovenAssignmentCount.Should().Be(1);
    }

    [Fact]
    public void Evaluate_treats_agentic_assignment_proven_when_assigned_path_rules_have_cited_evidence()
    {
        ExecutedEffectiveGovernanceSnapshotDescriptor descriptor = new()
        {
            PackAssignments =
            [
                new CommittedGovernancePackAssignmentSnapshot
                {
                    PolicyPackId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
                    PolicyPackVersion = "1.1.0",
                    ComplianceRuleKeys = ["agent-blast-001"],
                },
            ],
        };

        string scopeJson = ExecutedEffectiveGovernanceSnapshotJson.Serialize(descriptor);

        PolicyPackCoverageProofResult proof = PolicyPackCoverageProofEvaluator.Evaluate(
            scopeJson,
            findings: [],
            options: new PolicyPackCoverageProofOptions
            {
                SecureNowPathFindings =
                [
                    new AgenticAiMcpSecureNowPathRuleProofFinding
                    {
                        PathId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
                        Metadata = new Dictionary<string, string>(StringComparer.Ordinal)
                        {
                            [SecureNowArchitectConstants.AiAgentExposureMetadataKey] = "true",
                        },
                    },
                ],
            });

        proof.UnprovenAssignmentCount.Should().Be(0);
    }

    [Fact]
    public void Evaluate_treats_manifest_only_agent_assignment_proven_when_gpi_rules_satisfied()
    {
        ExecutedEffectiveGovernanceSnapshotDescriptor descriptor = new()
        {
            PackAssignments =
            [
                new CommittedGovernancePackAssignmentSnapshot
                {
                    PolicyPackId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc"),
                    PolicyPackVersion = "1.1.0",
                    ComplianceRuleKeys = ["agent-registry-001"],
                },
            ],
        };

        string scopeJson = ExecutedEffectiveGovernanceSnapshotJson.Serialize(descriptor);

        GoldenManifest manifest = new()
        {
            RunId = Guid.NewGuid().ToString("D"),
            SystemName = "demo",
            Services =
            [
                new ManifestService
                {
                    ServiceId = "agent",
                    ServiceName = "Agent",
                    Purpose = "MCP tool orchestration",
                },
            ],
        };

        PolicyPackCoverageProofResult proof = PolicyPackCoverageProofEvaluator.Evaluate(
            scopeJson,
            findings: [],
            options: new PolicyPackCoverageProofOptions { ExecuteGoldenManifest = manifest });

        proof.UnprovenAssignmentCount.Should().Be(0);
    }

    [Fact]
    public void Evaluate_counts_manifest_only_agent_assignment_unproven_without_gpi_surface()
    {
        ExecutedEffectiveGovernanceSnapshotDescriptor descriptor = new()
        {
            PackAssignments =
            [
                new CommittedGovernancePackAssignmentSnapshot
                {
                    PolicyPackId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd"),
                    PolicyPackVersion = "1.1.0",
                    ComplianceRuleKeys = ["agent-registry-001"],
                },
            ],
        };

        string scopeJson = ExecutedEffectiveGovernanceSnapshotJson.Serialize(descriptor);

        PolicyPackCoverageProofResult proof = PolicyPackCoverageProofEvaluator.Evaluate(
            scopeJson,
            findings: [],
            options: new PolicyPackCoverageProofOptions());

        proof.UnprovenAssignmentCount.Should().Be(1);
    }
}
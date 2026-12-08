using ArchLucid.Application.Governance.AgenticAiMcp;
using ArchLucid.Contracts.Common;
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

    [Fact]
    public void SatisfiesAnyHint_true_for_services_tags_path()
    {
        GoldenManifest manifest = new()
        {
            RunId = Guid.NewGuid().ToString("D"),
            SystemName = "hints-demo",
            Services =
            [
                new ManifestService
                {
                    ServiceName = "agent-orchestrator",
                    Tags = ["identity:workload"],
                },
            ],
        };

        AgenticAiMcpGoldenManifestEvidenceHintsProbe.SatisfiesAnyHint(
            manifest,
            ["services[].Tags"]).Should().BeTrue();
    }

    [Fact]
    public void SatisfiesAnyHint_false_for_tags_agenticLexeme_when_tags_are_generic()
    {
        GoldenManifest manifest = new()
        {
            RunId = Guid.NewGuid().ToString("D"),
            SystemName = "hints-demo",
            Services =
            [
                new ManifestService
                {
                    ServiceName = "billing-api",
                    Tags = ["env:prod"],
                },
            ],
        };

        AgenticAiMcpGoldenManifestEvidenceHintsProbe.SatisfiesAnyHint(
            manifest,
            ["services[].Tags.agenticLexeme"]).Should().BeFalse();
    }

    [Fact]
    public void SatisfiesAnyHint_true_for_tags_agenticLexeme_when_tag_mentions_mcp()
    {
        GoldenManifest manifest = new()
        {
            RunId = Guid.NewGuid().ToString("D"),
            SystemName = "hints-demo",
            Services =
            [
                new ManifestService
                {
                    ServiceName = "billing-api",
                    Tags = ["mcp-server:inventory-v2"],
                },
            ],
        };

        AgenticAiMcpGoldenManifestEvidenceHintsProbe.SatisfiesAnyHint(
            manifest,
            ["services[].Tags.agenticLexeme"]).Should().BeTrue();
    }

    [Fact]
    public void SatisfiesAnyHint_true_for_serviceName_agenticLexeme_hint()
    {
        GoldenManifest manifest = new()
        {
            RunId = Guid.NewGuid().ToString("D"),
            SystemName = "hints-demo",
            Services =
            [
                new ManifestService
                {
                    ServiceName = "agent-orchestrator",
                },
            ],
        };

        AgenticAiMcpGoldenManifestEvidenceHintsProbe.SatisfiesAnyHint(
            manifest,
            ["services[].ServiceName.agenticLexeme"]).Should().BeTrue();
    }

    [Fact]
    public void SatisfiesAnyHint_true_for_relationship_description_hint_with_tool_lexeme()
    {
        GoldenManifest manifest = new()
        {
            RunId = Guid.NewGuid().ToString("D"),
            SystemName = "hints-demo",
            Relationships =
            [
                new ManifestRelationship
                {
                    SourceId = "a",
                    TargetId = "b",
                    Description = "Invokes MCP tool for inventory lookup",
                },
            ],
        };

        AgenticAiMcpGoldenManifestEvidenceHintsProbe.SatisfiesAnyHint(
            manifest,
            ["relationships[].Description"]).Should().BeTrue();
    }

    [Fact]
    public void SatisfiesAnyHint_true_for_relationship_type_hint_with_invokes_tool()
    {
        GoldenManifest manifest = new()
        {
            RunId = Guid.NewGuid().ToString("D"),
            SystemName = "hints-demo",
            Relationships =
            [
                new ManifestRelationship
                {
                    SourceId = "a",
                    TargetId = "b",
                    RelationshipType = RelationshipType.InvokesTool,
                },
            ],
        };

        AgenticAiMcpGoldenManifestEvidenceHintsProbe.SatisfiesAnyHint(
            manifest,
            ["relationships[].relationshipType"]).Should().BeTrue();
    }
}
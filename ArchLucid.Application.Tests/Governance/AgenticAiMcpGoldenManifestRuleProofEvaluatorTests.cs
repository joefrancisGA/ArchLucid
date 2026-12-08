using ArchLucid.Application.Governance.AgenticAiMcp;
using ArchLucid.Contracts.Manifest;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Governance;

[Trait("Category", "Unit")]
public sealed class AgenticAiMcpGoldenManifestRuleProofEvaluatorTests
{
    [Fact]
    public void EvaluateRule_registry_001_proven_when_service_has_purpose()
    {
        GoldenManifest manifest = new()
        {
            RunId = Guid.NewGuid().ToString("D"),
            SystemName = "agentic-demo",
            Services =
            [
                new ManifestService
                {
                    ServiceId = "svc-1",
                    ServiceName = "AgentOrchestrator",
                    Purpose = "Invokes MCP tools for retrieval-augmented actions",
                },
            ],
        };

        AgenticAiMcpGoldenManifestRuleProofResult result =
            AgenticAiMcpGoldenManifestRuleProofEvaluator.EvaluateRule("agent-registry-001", manifest);

        result.Status.Should().Be(AgenticAiMcpGoldenManifestRuleProofStatus.Proven);
    }

    [Fact]
    public void EvaluateRule_registry_001_unproven_on_empty_manifest()
    {
        GoldenManifest manifest = new()
        {
            RunId = Guid.NewGuid().ToString("D"),
            SystemName = "agentic-demo",
        };

        AgenticAiMcpGoldenManifestRuleProofResult result =
            AgenticAiMcpGoldenManifestRuleProofEvaluator.EvaluateRule("agent-registry-001", manifest);

        result.Status.Should().Be(AgenticAiMcpGoldenManifestRuleProofStatus.Unproven);
    }

    [Fact]
    public void EvaluateRule_registry_002_proven_via_curated_agentic_lexeme_tag_hint()
    {
        string? repoRoot = DefaultPolicyPackCoverageTestSupport.TryFindRepoRoot();
        repoRoot.Should().NotBeNull();

        AgenticAiMcpCuratedRulesFileDocument document =
            AgenticAiMcpCuratedRulesDocumentLoader.LoadFromRepoRoot(repoRoot!);

        AgenticAiMcpCuratedRulesFileRule rule = document.Rules!.Single(r =>
            string.Equals(r.Id, "agent-registry-002", StringComparison.Ordinal));

        GoldenManifest manifest = new()
        {
            RunId = Guid.NewGuid().ToString("D"),
            SystemName = "agentic-demo",
            Services =
            [
                new ManifestService
                {
                    ServiceName = "billing-api",
                    Tags = ["mcp-server:inventory-v2"],
                },
            ],
        };

        AgenticAiMcpGoldenManifestRuleProofResult result =
            AgenticAiMcpGoldenManifestRuleProofEvaluator.EvaluateRule(
                "agent-registry-002",
                manifest,
                rule.EvidenceHints);

        result.Status.Should().Be(AgenticAiMcpGoldenManifestRuleProofStatus.Proven);
        result.Reason.Should().Contain("evidenceHints");
    }

    [Fact]
    public void EvaluateRule_auth_corpus_proven_when_required_controls_mention_managed_identity()
    {
        GoldenManifest manifest = new()
        {
            RunId = Guid.NewGuid().ToString("D"),
            SystemName = "agentic-demo",
            Governance = new ManifestGovernance
            {
                RequiredControls = ["Tool connections use managed identity only"],
            },
        };

        AgenticAiMcpGoldenManifestRuleProofResult result =
            AgenticAiMcpGoldenManifestRuleProofEvaluator.EvaluateRule("agent-auth-001", manifest);

        result.Status.Should().Be(AgenticAiMcpGoldenManifestRuleProofStatus.Proven);
    }
}
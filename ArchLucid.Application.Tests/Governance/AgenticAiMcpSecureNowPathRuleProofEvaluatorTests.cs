using ArchLucid.Application.Governance.AgenticAiMcp;
using ArchLucid.Core.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Governance;

[Trait("Category", "Unit")]
public sealed class AgenticAiMcpSecureNowPathRuleProofEvaluatorTests
{
    private readonly AgenticAiMcpCuratedRulesFileDocument document;

    public AgenticAiMcpSecureNowPathRuleProofEvaluatorTests()
    {
        string? repoRoot = DefaultPolicyPackCoverageTestSupport.TryFindRepoRoot()
            ?? throw new InvalidOperationException("Repo root not found for AI-06 artifact tests.");

        document = AgenticAiMcpCuratedRulesDocumentLoader.LoadFromRepoRoot(repoRoot);
    }

    [Fact]
    public void EvaluateRule_agent_blast_001_proven_when_ai_agent_exposure_path_cited()
    {
        Guid pathId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        AgenticAiMcpCuratedRulesFileRule rule = RequireRule("agent-blast-001");

        AgenticAiMcpSecureNowPathRuleProofResult result = AgenticAiMcpSecureNowPathRuleProofEvaluator.EvaluateRule(
            rule,
            new AgenticAiMcpSecureNowPathRuleProofRequest
            {
                Findings =
                [
                    new AgenticAiMcpSecureNowPathRuleProofFinding
                    {
                        PathId = pathId,
                        Metadata = new Dictionary<string, string>(StringComparer.Ordinal)
                        {
                            [SecureNowArchitectConstants.AiAgentExposureMetadataKey] = "true",
                        },
                    },
                ],
            });

        result.Status.Should().Be(AgenticAiMcpSecureNowPathRuleProofStatus.Proven);
    }

    [Fact]
    public void EvaluateRule_agent_gate_003_unproven_when_content_safety_only()
    {
        AgenticAiMcpCuratedRulesFileRule rule = RequireRule("agent-gate-003");

        AgenticAiMcpSecureNowPathRuleProofResult result = AgenticAiMcpSecureNowPathRuleProofEvaluator.EvaluateRule(
            rule,
            new AgenticAiMcpSecureNowPathRuleProofRequest
            {
                ContentSafetyFilterEnabled = true,
                Findings = [],
            });

        result.Status.Should().Be(AgenticAiMcpSecureNowPathRuleProofStatus.Unproven);
        result.Reason.Should().Contain("Content safety");
    }

    [Fact]
    public void EvaluateRule_agent_bounds_003_unproven_without_path_id()
    {
        AgenticAiMcpCuratedRulesFileRule rule = RequireRule("agent-bounds-003");

        AgenticAiMcpSecureNowPathRuleProofResult result = AgenticAiMcpSecureNowPathRuleProofEvaluator.EvaluateRule(
            rule,
            new AgenticAiMcpSecureNowPathRuleProofRequest
            {
                Findings =
                [
                    new AgenticAiMcpSecureNowPathRuleProofFinding
                    {
                        Metadata = new Dictionary<string, string>(StringComparer.Ordinal)
                        {
                            [SecureNowArchitectConstants.AiRetrievalStoreWriteExposureMetadataKey] = "true",
                        },
                    },
                ],
            });

        result.Status.Should().Be(AgenticAiMcpSecureNowPathRuleProofStatus.Unproven);
    }

    [Fact]
    public void EvaluateRule_manifest_only_rule_is_not_applicable_for_path_proof()
    {
        AgenticAiMcpCuratedRulesFileRule rule = RequireRule("agent-registry-001");

        AgenticAiMcpSecureNowPathRuleProofResult result = AgenticAiMcpSecureNowPathRuleProofEvaluator.EvaluateRule(
            rule,
            new AgenticAiMcpSecureNowPathRuleProofRequest());

        result.Status.Should().Be(AgenticAiMcpSecureNowPathRuleProofStatus.NotApplicable);
    }

    private AgenticAiMcpCuratedRulesFileRule RequireRule(string ruleId) =>
        document.Rules!.Single(r => string.Equals(r.Id, ruleId, StringComparison.Ordinal));
}
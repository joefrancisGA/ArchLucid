using ArchLucid.Application.Governance.AgenticAiMcp;
using ArchLucid.Contracts.Governance.PolicyPacks;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Governance;

[Trait("Category", "Unit")]
public sealed class AgenticAiMcpProofDispositionCatalogBuilderTests
{
    [Fact]
    public void TryBuild_returns_33_rules_with_proof_kinds()
    {
        AgenticAiMcpProofDispositionCatalogResponse? catalog = AgenticAiMcpProofDispositionCatalogBuilder.TryBuild();

        catalog.Should().NotBeNull();
        catalog!.Rules.Should().HaveCount(33);
        catalog.Rules.Should().Contain(row =>
            row.RuleId == "agent-gate-003"
            && row.ProofKind == "SecureNowPath"
            && row.SatisfactionSummary.Contains("content-safety", StringComparison.OrdinalIgnoreCase));
        catalog.Rules.Should().Contain(row =>
            row.RuleId == "agent-registry-001"
            && row.ProofKind == "GoldenManifest");
    }
}
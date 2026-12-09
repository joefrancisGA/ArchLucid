using ArchLucid.Application.Governance.AgenticAiMcp;
using ArchLucid.Application.Governance.DefaultPolicyPacks;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Governance;

[Trait("Category", "Unit")]
public sealed class AgenticAiMcpPackArtifactTests
{
    [Fact]
    public void Curated_rules_artifact_has_disclaimer_and_no_critical_severity()
    {
        string? repoRoot = DefaultPolicyPackCoverageTestSupport.TryFindRepoRoot();
        repoRoot.Should().NotBeNull();

        AgenticAiMcpCuratedRulesFileDocument document =
            AgenticAiMcpCuratedRulesDocumentLoader.LoadFromRepoRoot(repoRoot!);

        document.Pack!.FrameworkMappingDisclaimer.Should().Contain(
            AgenticAiMcpPackConstants.FrameworkMappingDisclaimerSubstring);
        document.Pack.Description.Should().Contain("not safety certification");

        document.Rules.Should().NotContain(r =>
            string.Equals(r.Severity, "Critical", StringComparison.OrdinalIgnoreCase));

        document.Rules.Should().HaveCount(33);
        document.Pack!.Version.Should().Be("1.1.2");

        AgenticAiMcpCuratedRulesFileRule registryInventory = document.Rules!.Single(r =>
            string.Equals(r.Id, "agent-registry-001", StringComparison.Ordinal));

        registryInventory.EvidenceHints.Should().Contain("services[].Tags.agenticLexeme");
        registryInventory.EvidenceHints.Should().Contain("relationships[].Description");
    }

    [Fact]
    public void Bundled_catalog_loads_embedded_curated_rules()
    {
        AgenticAiMcpCuratedRulesFileDocument? bundled = AgenticAiMcpBundledCuratedRulesCatalog.TryGetBundled();

        bundled.Should().NotBeNull();
        bundled!.Rules.Should().HaveCount(33);
    }

    [Fact]
    public void Bundled_manifest_includes_agentic_ai_mcp_pack()
    {
        IReadOnlyList<DefaultPolicyPackBundleDefinition> bundles = DefaultPolicyPackBundledManifest.LoadBundles();

        bundles.Select(b => b.DisplayName).Should().Contain(DefaultPolicyPackCatalog.AgenticAiMcpDisplayName);
    }
}
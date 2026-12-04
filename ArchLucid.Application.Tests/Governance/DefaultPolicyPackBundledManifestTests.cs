using System.Text.Json;

using ArchLucid.Application.Governance.DefaultPolicyPacks;
using ArchLucid.Contracts.Governance;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Governance;

[Trait("Category", "Unit")]
public sealed class DefaultPolicyPackBundledManifestTests
{
    [Theory]
    [InlineData("""{"PACK.DISPLAYNAME":"  Sample pack  "}""", "Sample pack")]
    [InlineData("""{"PACK.DISPLAYNAME":"Alias","pack.displayName":"Canonical"}""", "Canonical")]
    [InlineData("""{"PACK.DISPLAYNAME":"Alias","pack.displayName":"  "}""", null)]
    [InlineData("""{"PACK.DISPLAYNAME":"First","Pack.DisplayName":"Second"}""", null)]
    [InlineData("""{"pack.description":"Not a name"}""", null)]
    public void ReadDisplayMetadata_only_uses_a_unique_noncanonical_key_when_canonical_is_absent(
        string metadataJson, string? expected)
    {
        PolicyPackContentDocument document = JsonSerializer.Deserialize<PolicyPackContentDocument>(
            $$"""{"metadata":{{metadataJson}}}""")!;

        DefaultPolicyPackBundledManifest.ReadDisplayMetadata(document, "pack.displayName").Should().Be(expected);
    }

    [Fact]
    public void LoadBundles_returns_forty_nine_ga_bundles_with_metadata()
    {
        IReadOnlyList<DefaultPolicyPackBundleDefinition> bundles = DefaultPolicyPackBundledManifest.LoadBundles();

        bundles.Should().HaveCount(49);
        bundles.Should().OnlyContain(b => !string.IsNullOrWhiteSpace(b.DisplayName));
        bundles.Should().OnlyContain(b => !string.IsNullOrWhiteSpace(b.Description));
        bundles.Should().OnlyContain(b => b.ContentJson.Contains("complianceRuleKeys", StringComparison.Ordinal));
        bundles.Select(b => b.DisplayName).Should().Contain(DefaultPolicyPackCatalog.AiGovernanceDisplayName);
        bundles.Select(b => b.DisplayName).Should().Contain("GDPR Compliance Baseline");
    }
}

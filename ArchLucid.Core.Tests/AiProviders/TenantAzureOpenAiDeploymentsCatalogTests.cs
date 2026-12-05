using ArchLucid.Core.AiProviders;

using FluentAssertions;

namespace ArchLucid.Core.Tests.AiProviders;

[Trait("Category", "Unit")]
public sealed class TenantAzureOpenAiDeploymentsCatalogTests
{
    [Fact]
    public void ResolveDeploymentName_uses_tier_mapping_when_present()
    {
        string json = """{"default":"gpt-4o-mini","Economy":"gpt-4o-mini","Balanced":"gpt-4o"}""";

        string resolved = TenantAzureOpenAiDeploymentsCatalog.ResolveDeploymentName(json, "Balanced");

        resolved.Should().Be("gpt-4o");
    }

    [Fact]
    public void ResolveDeploymentName_matches_default_key_case_insensitively()
    {
        string json = """{"Default":"mapped-deploy","Balanced":"tier-deploy"}""";

        TenantAzureOpenAiDeploymentsCatalog.ResolveDeploymentName(json, "Other")
            .Should().Be("mapped-deploy");
    }

    [Fact]
    public void ResolveDeploymentName_matches_tier_key_case_insensitively()
    {
        string json = """{"default":"fallback-deploy","balanced":"tier-deploy"}""";

        TenantAzureOpenAiDeploymentsCatalog.ResolveDeploymentName(json, "Balanced")
            .Should().Be("tier-deploy");
    }

    [Fact]
    public void ResolveDeploymentName_matches_a_padded_tier_key()
    {
        const string json = """{"default":"fallback-deploy"," Balanced ":"tier-deploy"}""";

        TenantAzureOpenAiDeploymentsCatalog.ResolveDeploymentName(json, "contract-model", "balanced")
            .Should().Be("tier-deploy");
    }

    [Fact]
    public void TryParse_reports_conflicting_tier_keys_as_invalid_configuration()
    {
        Dictionary<string, string> configuration = new(StringComparer.Ordinal)
        {
            ["Balanced"] = "managed-example",
            ["balanced"] = "batch-example",
        };

        bool parsed = TenantAzureOpenAiDeploymentsCatalog.TryParse(
            TenantAzureOpenAiDeploymentsCatalog.Serialize(configuration),
            out IReadOnlyDictionary<string, string> deployments,
            out string? error);

        parsed.Should().BeFalse();
        deployments.Should().BeEmpty();
        error.Should().NotBeNullOrWhiteSpace();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("[]")]
    [InlineData("{}")]
    [InlineData("{\"Balanced\":\"  \"}")]
    [InlineData("{\"Balanced\":5}")]
    [InlineData("{\"Balanced\":\"primary\",\"Balanced\":\"secondary\"}")]
    [InlineData("{\"Balanced\":\"primary\",\" balanced \":\"secondary\"}")]
    public void TryParse_reports_invalid_or_empty_configuration(string? configuration)
    {
        bool parsed = TenantAzureOpenAiDeploymentsCatalog.TryParse(
            configuration,
            out IReadOnlyDictionary<string, string> deployments,
            out string? error);

        parsed.Should().BeFalse();
        deployments.Should().BeEmpty();
        error.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public void TryParse_returns_case_insensitive_tier_keys()
    {
        bool parsed = TenantAzureOpenAiDeploymentsCatalog.TryParse(
            """{"Default":"mapped-deploy"}""",
            out IReadOnlyDictionary<string, string> deployments,
            out string? error);

        parsed.Should().BeTrue();
        error.Should().BeNull();
        deployments.TryGetValue("default", out string? deployment).Should().BeTrue();
        deployment.Should().Be("mapped-deploy");
    }
}

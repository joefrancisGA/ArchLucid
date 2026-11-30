using ArchLucid.Application.AiProviders;
using ArchLucid.Contracts.Admin;
using ArchLucid.Core.AiProviders;

using FluentAssertions;

namespace ArchLucid.Application.Tests.AiProviders;

[Trait("Category", "Unit")]
public sealed class TenantAzureOpenAiConnectionUpsertValidationTests
{
    [Fact]
    public void TryBuildCommand_RejectsSecretNamesThatLookLikeUrls()
    {
        TenantAzureOpenAiConnectionUpsertRequest request = new()
        {
            Endpoint = "https://contoso.openai.azure.com",
            ApiKeyKeyVaultSecretName = "https://vault/contoso-key",
            DeploymentsJson = """{"default":"gpt-4o"}""",
        };

        bool ok = TenantAzureOpenAiConnectionUpsertValidation.TryBuildCommand(request, out _, out string? error);

        ok.Should().BeFalse();
        error.Should().Contain("Key Vault secret name");
    }

    [Fact]
    public void TryBuildCommand_AcceptsValidPayload()
    {
        TenantAzureOpenAiConnectionUpsertRequest request = new()
        {
            Endpoint = "https://contoso.openai.azure.com/",
            ApiKeyKeyVaultSecretName = "tenant-contoso-azure-openai-api-key",
            DeploymentsJson = """{"default":"gpt-4o"}""",
            Label = "Primary",
        };

        bool ok = TenantAzureOpenAiConnectionUpsertValidation.TryBuildCommand(request, out TenantAzureOpenAiConnectionUpsertCommand? command, out string? error);

        ok.Should().BeTrue();
        error.Should().BeNull();
        command!.Endpoint.Should().Be("https://contoso.openai.azure.com");
        command.ApiKeyKeyVaultSecretName.Should().Be("tenant-contoso-azure-openai-api-key");
    }

    [Theory]
    [InlineData("2147483647")]
    [InlineData("-2147483648")]
    public void TryBuildCommand_RejectsUndefinedAuthModes(string authMode)
    {
        TenantAzureOpenAiConnectionUpsertRequest request = new()
        {
            Endpoint = "https://contoso.openai.azure.com",
            ApiKeyKeyVaultSecretName = "tenant-contoso-azure-openai-api-key",
            DeploymentsJson = """{"default":"gpt-4o"}""",
            AuthMode = authMode,
        };

        TenantAzureOpenAiConnectionUpsertValidation.TryBuildCommand(request, out _, out string? error)
            .Should().BeFalse();
        error.Should().Contain("AuthMode");
    }

}

[Trait("Category", "Unit")]
public sealed class TenantAzureOpenAiDeploymentsCatalogTests
{
    [Theory]
    [InlineData("Economy", "managed-standard", "customer-economy")]
    [InlineData("Premium", "managed-standard", "customer-legacy")]
    [InlineData("Premium", "unmapped-managed", "customer-default")]
    public void ResolveDeploymentName_prefers_tier_and_preserves_legacy_deployment_key(
        string tier, string managedDeployment, string expected)
    {
        const string json = """
            {"default":"customer-default","Economy":"customer-economy","managed-standard":"customer-legacy"}
            """;
        TenantAzureOpenAiDeploymentsCatalog.ResolveDeploymentName(json, managedDeployment, tier).Should().Be(expected);
    }

    [Fact]
    public void ResolveDeploymentName_UsesTierMappingWhenPresent()
    {
        string json = """{"default":"gpt-4o-mini","Economy":"gpt-4o-mini","Balanced":"gpt-4o"}""";

        string resolved = TenantAzureOpenAiDeploymentsCatalog.ResolveDeploymentName(json, "Balanced");

        resolved.Should().Be("gpt-4o");
    }
}

using ArchLucid.Host.Core.Configuration;
using ArchLucid.Host.Core.Startup.Validation;
using ArchLucid.Host.Core.Startup.Validation.Rules;

using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

using Moq;

namespace ArchLucid.Host.Core.Tests.Startup.Validation;

[Trait("Category", "Unit")]
public sealed class SecureNowHostingBindingRulesTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("ArchLucidHosted")]
    public void Hosted_mode_does_not_require_the_in_tenant_bindings(string? mode)
    {
        Dictionary<string, string?> settings = [];

        if (mode is not null)
            settings.Add("SecureNow:Hosting", mode);

        Assert.Empty(CollectErrors(settings));
    }

    [Theory]
    [InlineData("In-tenant")]
    [InlineData(" ")]
    [InlineData("2")]
    public void Invalid_explicit_mode_does_not_fall_back_to_hosted(string mode)
    {
        string error = Assert.Single(CollectErrors(new() { ["SecureNow:Hosting"] = mode }));
        Assert.Contains("must be ArchLucidHosted or InTenant", error);
    }

    [Fact]
    public void In_tenant_binding_validates_without_optional_redis_cosmos_or_logic_apps()
    {
        Assert.Empty(CollectErrors(CreateInTenantSettings()));
    }

    [Theory]
    [InlineData("Api")]
    [InlineData("Worker")]
    public void Startup_validation_requires_both_catalog_bindings_and_the_blob_endpoint(string role)
    {
        Dictionary<string, string?> settings = CreateInTenantSettings();
        settings["Hosting:Role"] = role;
        settings.Remove("ArtifactLargePayload:AzureBlobServiceUri");
        IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        Mock<IWebHostEnvironment> environment = new();
        environment.SetupGet(host => host.EnvironmentName).Returns(Environments.Development);

        IReadOnlyList<string> errors = ArchLucidConfigurationRules.CollectErrors(configuration, environment.Object);

        Assert.Contains(errors, error => error.StartsWith("ConnectionStrings:ArchLucidSystem is required", StringComparison.Ordinal));
        Assert.Contains(errors, error => error.StartsWith("ArchLucid:SqlTopology:TenantCatalogConnectionStringTemplate is required", StringComparison.Ordinal));
        Assert.Contains(errors, error => error.StartsWith("SecureNow:Hosting=InTenant requires ArtifactLargePayload:", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("ArchLucid:StorageProvider", "InMemory", "durable Sql")]
    [InlineData("ArchLucid:SqlTopology:Mode", "SingleCatalog", "SystemWithPerTenantCatalogs")]
    [InlineData("ArtifactLargePayload:BlobProvider", "Local", "BlobProvider=AzureBlob")]
    [InlineData("ArtifactLargePayload:AzureBlobServiceUri", null, "AzureBlobServiceUri")]
    [InlineData("ArtifactLargePayload:AzureBlobServiceUri", "http://blob.example", "AzureBlobServiceUri")]
    [InlineData("ArtifactLargePayload:AzureBlobServiceUri", "https://blob.example/?sig=example", "AzureBlobServiceUri")]
    [InlineData("ArchLucid:Secrets:Provider", "EnvironmentVariable", "Provider=KeyVault")]
    [InlineData("ArchLucid:Secrets:KeyVaultUri", null, "KeyVaultUri")]
    public void In_tenant_mode_rejects_missing_or_unsuitable_bindings(string key, string? value, string expected)
    {
        Dictionary<string, string?> settings = CreateInTenantSettings();
        settings[key] = value;

        Assert.Contains(expected, Assert.Single(CollectErrors(settings)));
    }

    private static Dictionary<string, string?> CreateInTenantSettings() => new()
    {
        ["SecureNow:Hosting"] = "InTenant",
        ["ArchLucid:StorageProvider"] = "Sql",
        ["ArchLucid:SqlTopology:Mode"] = "SystemWithPerTenantCatalogs",
        ["ArtifactLargePayload:BlobProvider"] = "AzureBlob",
        ["ArtifactLargePayload:AzureBlobServiceUri"] = "https://blob.example",
        ["ArchLucid:Secrets:Provider"] = "KeyVault",
        ["ArchLucid:Secrets:KeyVaultUri"] = "https://vault.example/"
    };

    private static List<string> CollectErrors(Dictionary<string, string?> settings)
    {
        IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        List<string> errors = [];
        SecureNowHostingBindingRules.Collect(
            configuration, ArchLucidConfigurationBridge.ResolveArchLucidOptions(configuration), errors);
        return errors;
    }
}

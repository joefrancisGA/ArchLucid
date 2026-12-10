using ArchLucid.Host.Core.Startup.Validation.Rules;

using FluentAssertions;

using Microsoft.Extensions.Configuration;

using Xunit;

namespace ArchLucid.Host.Core.Tests.Startup.Validation;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class HostingModeTerraformLeafBindingRulesTests
{
    [Fact]
    public void Collect_fails_closed_when_in_tenant_host_binding_keys_are_missing()
    {
        Dictionary<string, string?> settings = new()
        {
            ["ArchLucid:StorageProvider"] = "Sql",
            ["SecureNow:Hosting"] = "InTenant",
            ["AgentExecution:Mode"] = "Simulator",
        };

        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(settings)
            .Build();

        List<string> errors = [];
        HostingModeTerraformLeafBindingRules.Collect(configuration, errors);

        errors.Should().Contain(error => error.Contains("ConnectionStrings:ArchLucid", StringComparison.Ordinal));
        errors.Should().Contain(error => error.Contains("AzureOpenAI:Endpoint", StringComparison.Ordinal));
    }

    [Fact]
    public void Collect_passes_for_in_tenant_fixture_with_required_bindings_and_bound_leaves()
    {
        Dictionary<string, string?> settings = new()
        {
            ["ArchLucid:StorageProvider"] = "Sql",
            ["SecureNow:Hosting"] = "InTenant",
            ["ConnectionStrings:ArchLucid"] = "Server=tcp:example.database.windows.net;Database=al;",
            ["AzureOpenAI:Endpoint"] = "https://example.openai.azure.com/",
            ["ArchLucid:Composition:BoundTerraformLeaves:0"] = "infra/terraform-securenow-in-tenant",
            ["AgentExecution:Mode"] = "Simulator",
        };

        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(settings)
            .Build();

        List<string> errors = [];
        HostingModeTerraformLeafBindingRules.Collect(configuration, errors);

        errors.Should().BeEmpty();
    }

    [Fact]
    public void SecureNow_hosting_rule_rejects_unknown_mode_value()
    {
        Dictionary<string, string?> settings = new()
        {
            ["SecureNow:Hosting"] = "CustomerHosted",
        };

        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(settings)
            .Build();

        List<string> errors = [];
        SecureNowHostingConfigurationRules.Collect(configuration, errors);

        errors.Should().ContainSingle(error => error.Contains("SecureNow:Hosting", StringComparison.Ordinal));
    }
}
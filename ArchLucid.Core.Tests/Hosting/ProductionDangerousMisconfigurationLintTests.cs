using ArchLucid.Core.Hosting;

using FluentAssertions;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace ArchLucid.Core.Tests.Hosting;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class ProductionDangerousMisconfigurationLintTests
{
    [Fact]
    public void AppliesDangerousFailFast_development_default_is_false()
    {
        IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(
                new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase))
            .Build();

        ProductionDangerousMisconfigurationLint.AppliesDangerousFailFast(Environments.Development, configuration)
            .Should()
            .BeFalse();
    }

    [Fact]
    public void AppliesDangerousFailFast_archlucid_production_on_development_aspnet_is_true()
    {
        Dictionary<string, string?> data = new(StringComparer.OrdinalIgnoreCase)
        {
            ["ARCHLUCID_ENVIRONMENT"] = "Production",
        };

        IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(data).Build();

        ProductionDangerousMisconfigurationLint.AppliesDangerousFailFast(Environments.Development, configuration)
            .Should()
            .BeTrue();
    }

    [Fact]
    public void AppliesDangerousFailFast_staging_with_strict_is_true()
    {
        Dictionary<string, string?> data = new(StringComparer.OrdinalIgnoreCase) { ["ProductionValidation:Strict"] = "true" };

        IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(data).Build();

        ProductionDangerousMisconfigurationLint.AppliesDangerousFailFast(Environments.Staging, configuration)
            .Should()
            .BeTrue();
    }

    [Fact]
    public void DescribeFailFastFindings_staging_without_strict_does_not_apply()
    {
        Dictionary<string, string?> data = new(StringComparer.OrdinalIgnoreCase)
        {
            ["ArchLucidAuth:Mode"] = "JwtBearer",
        };

        IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(data).Build();

        ProductionDangerousMisconfigurationLint.DescribeFailFastFindings(configuration, Environments.Staging)
            .Should()
            .BeEmpty();
    }

    [Fact]
    public void DescribeFailFastFindings_staging_without_strict_development_bypass_all_emits_rule_name()
    {
        Dictionary<string, string?> data = new(StringComparer.OrdinalIgnoreCase)
        {
            ["Authentication:ApiKey:DevelopmentBypassAll"] = "true",
        };

        IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(data).Build();

        IReadOnlyList<HostingMisconfigurationWarning> warnings =
            ProductionDangerousMisconfigurationLint.DescribeFailFastFindings(configuration, Environments.Staging);

        warnings.Should()
            .Contain(
                w => w.RuleName
                    == ProductionLikeHostingMisconfigurationAdvisorRuleNames.AuthenticationApiKeyDevelopmentBypassAllDisallowed);
    }

    [Fact]
    public void DescribeFailFastFindings_staging_without_strict_development_bypass_mode_emits_rule_name()
    {
        Dictionary<string, string?> data = new(StringComparer.OrdinalIgnoreCase)
        {
            ["ArchLucidAuth:Mode"] = "DevelopmentBypass",
        };

        IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(data).Build();

        IReadOnlyList<HostingMisconfigurationWarning> warnings =
            ProductionDangerousMisconfigurationLint.DescribeFailFastFindings(configuration, Environments.Staging);

        HostingMisconfigurationWarning first = warnings.Should().ContainSingle().Subject;
        first.RuleName.Should().Be(ProductionLikeHostingMisconfigurationAdvisorRuleNames.AuthModeDevelopmentBypassDisallowed);
    }

    [Fact]
    public void DescribeFailFastFindings_non_development_environment_development_bypass_mode_emits_rule_name()
    {
        Dictionary<string, string?> data = new(StringComparer.OrdinalIgnoreCase)
        {
            ["ArchLucidAuth:Mode"] = "DevelopmentBypass",
        };

        IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(data).Build();

        IReadOnlyList<HostingMisconfigurationWarning> warnings =
            ProductionDangerousMisconfigurationLint.DescribeFailFastFindings(configuration, "Test");

        HostingMisconfigurationWarning first = warnings.Should().ContainSingle().Subject;
        first.RuleName.Should().Be(ProductionLikeHostingMisconfigurationAdvisorRuleNames.AuthModeDevelopmentBypassDisallowed);
    }

    [Fact]
    public void DescribeFailFastFindings_production_development_bypass_emits_stable_rule_and_aspnet_env_hint()
    {
        Dictionary<string, string?> data = new(StringComparer.OrdinalIgnoreCase)
        {
            ["ArchLucidAuth:Mode"] = "DevelopmentBypass",
        };

        IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(data).Build();

        IReadOnlyList<HostingMisconfigurationWarning> warnings =
            ProductionDangerousMisconfigurationLint.DescribeFailFastFindings(configuration, Environments.Production);

        HostingMisconfigurationWarning first = warnings.Should().ContainSingle().Subject;
        first.RuleName.Should().Be(
            ProductionLikeHostingMisconfigurationAdvisorRuleNames.AuthModeDevelopmentBypassDisallowed);
        first.Message.Should().ContainEquivalentOf("ASPNETCORE_ENVIRONMENT");
    }

    [Fact]
    public void DescribeFailFastFindings_staging_strict_jwt_without_authority_or_pem_emits_stable_rule_name()
    {
        Dictionary<string, string?> data = new(StringComparer.OrdinalIgnoreCase)
        {
            ["ProductionValidation:Strict"] = "true",
            ["ArchLucidAuth:Mode"] = "JwtBearer",
        };

        IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(data).Build();

        IReadOnlyList<HostingMisconfigurationWarning> warnings =
            ProductionDangerousMisconfigurationLint.DescribeFailFastFindings(configuration, Environments.Staging);

        HostingMisconfigurationWarning first = warnings.Should().ContainSingle().Subject;
        first.RuleName.Should().Be(ProductionLikeHostingMisconfigurationAdvisorRuleNames.JwtBearerMissingAuthorityAndPem);
    }

    [Fact]
    public void DescribeFailFastFindings_production_real_agent_without_redaction_emits_rule_name()
    {
        Dictionary<string, string?> data = new(StringComparer.OrdinalIgnoreCase)
        {
            ["AgentExecution:Mode"] = "Real",
            ["AgentExecution:CompletionClient"] = "AzureOpenAi",
            ["AzureOpenAI:Endpoint"] = "https://x.openai.azure.com",
            ["AzureOpenAI:ApiKey"] = "k",
            ["AzureOpenAI:DeploymentName"] = "d",
            ["LlmPromptRedaction:Enabled"] = "false",
        };

        IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(data).Build();

        IReadOnlyList<HostingMisconfigurationWarning> warnings =
            ProductionDangerousMisconfigurationLint.DescribeFailFastFindings(configuration, Environments.Production);

        warnings.Should()
            .Contain(
                w => w.RuleName
                    == ProductionLikeHostingMisconfigurationAdvisorRuleNames.LlmPromptRedactionRequiredForRealMode);
    }

    [Fact]
    public void DescribeFailFastFindings_require_telemetry_export_when_unconfigured_emits_rule_name()
    {
        Dictionary<string, string?> data = new(StringComparer.OrdinalIgnoreCase)
        {
            ["ProductionValidation:RequireTelemetryExport"] = "true",
        };

        IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(data).Build();

        IReadOnlyList<HostingMisconfigurationWarning> warnings =
            ProductionDangerousMisconfigurationLint.DescribeFailFastFindings(configuration, Environments.Production);

        warnings.Should()
            .Contain(w => w.RuleName == ProductionLikeHostingMisconfigurationAdvisorRuleNames.TelemetryExportRequiredMissing);
    }

    [Fact]
    public void AppliesDangerousFailFast_whitespace_aspnet_environment_throws()
    {
        IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(
                new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase))
            .Build();

        Action act = () => ProductionDangerousMisconfigurationLint.AppliesDangerousFailFast("   ", configuration);

        act.Should().Throw<ArgumentException>().WithParameterName("aspNetCoreEnvironmentName");
    }

    [Fact]
    public void DescribeFailFastFindings_whitespace_aspnet_environment_throws()
    {
        IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(
                new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase))
            .Build();

        Action act = () => ProductionDangerousMisconfigurationLint.DescribeFailFastFindings(configuration, "   ");

        act.Should().Throw<ArgumentException>().WithParameterName("aspNetCoreEnvironmentName");
    }

    [Fact]
    public void DescribeFailFastFindings_otlp_endpoint_with_enabled_false_still_requires_other_sink()
    {
        Dictionary<string, string?> data = new(StringComparer.OrdinalIgnoreCase)
        {
            ["ProductionValidation:RequireTelemetryExport"] = "true",
            ["Observability:Otlp:Endpoint"] = "https://otlp.example",
            ["Observability:Otlp:Enabled"] = "false",
        };

        IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(data).Build();

        IReadOnlyList<HostingMisconfigurationWarning> warnings =
            ProductionDangerousMisconfigurationLint.DescribeFailFastFindings(configuration, Environments.Production);

        warnings.Should()
            .Contain(w => w.RuleName == ProductionLikeHostingMisconfigurationAdvisorRuleNames.TelemetryExportRequiredMissing);
    }

    [Fact]
    public void DescribeFailFastFindings_real_mode_echo_client_skips_redaction_rule()
    {
        Dictionary<string, string?> data = new(StringComparer.OrdinalIgnoreCase)
        {
            ["AgentExecution:Mode"] = "Real",
            ["AgentExecution:CompletionClient"] = "Echo",
            ["LlmPromptRedaction:Enabled"] = "false",
        };

        IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(data).Build();

        IReadOnlyList<HostingMisconfigurationWarning> warnings =
            ProductionDangerousMisconfigurationLint.DescribeFailFastFindings(configuration, Environments.Production);

        warnings.Should()
            .NotContain(
                w => w.RuleName
                    == ProductionLikeHostingMisconfigurationAdvisorRuleNames.LlmPromptRedactionRequiredForRealMode);
    }

    [Fact]
    public void DescribeFailFastFindings_staging_strict_jwt_with_local_pem_and_authority_does_not_emit_local_pem_rule()
    {
        Dictionary<string, string?> data = new(StringComparer.OrdinalIgnoreCase)
        {
            ["ProductionValidation:Strict"] = "true",
            ["ArchLucidAuth:Mode"] = "JwtBearer",
            ["ArchLucidAuth:Authority"] = "https://login.microsoftonline.com/contoso",
            ["ArchLucidAuth:JwtSigningPublicKeyPemPath"] = "/tmp/jwt.pem",
        };

        IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(data).Build();

        IReadOnlyList<HostingMisconfigurationWarning> warnings =
            ProductionDangerousMisconfigurationLint.DescribeFailFastFindings(configuration, Environments.Staging);

        warnings.Should()
            .NotContain(
                w => w.RuleName
                    == ProductionLikeHostingMisconfigurationAdvisorRuleNames.JwtBearerLocalPemDisallowedProductionProfile);
    }

    [Fact]
    public void DescribeFailFastFindings_production_profile_jwt_with_local_pem_emits_local_pem_rule()
    {
        Dictionary<string, string?> data = new(StringComparer.OrdinalIgnoreCase)
        {
            ["ArchLucidAuth:Mode"] = "JwtBearer",
            ["ArchLucidAuth:JwtSigningPublicKeyPemPath"] = "/tmp/jwt.pem",
        };

        IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(data).Build();

        IReadOnlyList<HostingMisconfigurationWarning> warnings =
            ProductionDangerousMisconfigurationLint.DescribeFailFastFindings(configuration, Environments.Production);

        warnings.Should()
            .Contain(
                w => w.RuleName
                    == ProductionLikeHostingMisconfigurationAdvisorRuleNames.JwtBearerLocalPemDisallowedProductionProfile);
    }
}

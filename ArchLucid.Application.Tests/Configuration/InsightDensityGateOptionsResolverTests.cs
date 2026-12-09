using ArchLucid.Application.Configuration;
using ArchLucid.Application.Tests.Support;
using ArchLucid.Core.DevTesting;
using ArchLucid.Core.Findings;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Tenancy;
using ArchLucid.Persistence.Tenancy;

using FluentAssertions;

using Microsoft.Extensions.Options;

namespace ArchLucid.Application.Tests.Configuration;

[Trait("Category", "Unit")]
public sealed class InsightDensityGateOptionsResolverTests
{
    [Fact]
    public void Resolve_without_tenant_scope_applies_real_execution_mode_policy()
    {
        InsightDensityGateOptions host = new() { EnableLlmJudge = false };
        InsightDensityGateOptionsResolver resolver = CreateResolver(
            host,
            new FixedScopeContextProvider(new ScopeContext { TenantId = Guid.Empty }),
            new InMemoryTenantSettingsRepository(),
            DevAgentExecutionModeHeaderNames.Real);

        InsightDensityGateOptions effective = resolver.Resolve();

        effective.EnableLlmJudge.Should().BeTrue();
        host.EnableLlmJudge.Should().BeFalse("resolve must clone host options, not mutate them");
    }

    [Fact]
    public async Task Resolve_in_real_mode_ignores_unparseable_tenant_llm_judge_override()
    {
        Guid tenantId = Guid.NewGuid();
        InMemoryTenantSettingsRepository settings = new();
        await settings.UpsertAsync(
            tenantId,
            TenantSettingKeys.FindingsInsightDensityLlmJudgeEnabled,
            "maybe",
            CancellationToken.None);

        InsightDensityGateOptions host = new() { EnableLlmJudge = false };
        InsightDensityGateOptionsResolver resolver = CreateResolver(
            host,
            new FixedScopeContextProvider(new ScopeContext { TenantId = tenantId }),
            settings,
            DevAgentExecutionModeHeaderNames.Real);

        InsightDensityGateOptions effective = resolver.Resolve();

        effective.EnableLlmJudge.Should().BeTrue("unparseable overrides are treated as absent in Real mode");
        host.EnableLlmJudge.Should().BeFalse();
    }

    [Fact]
    public async Task Resolve_with_parsed_tenant_override_in_simulator_leaves_host_unmutated()
    {
        Guid tenantId = Guid.NewGuid();
        InMemoryTenantSettingsRepository settings = new();
        await settings.UpsertAsync(
            tenantId,
            TenantSettingKeys.FindingsInsightDensityLlmJudgeEnabled,
            "true",
            CancellationToken.None);

        InsightDensityGateOptions host = new() { EnableLlmJudge = false };
        InsightDensityGateOptionsResolver resolver = CreateResolver(
            host,
            new FixedScopeContextProvider(new ScopeContext { TenantId = tenantId }),
            settings,
            DevAgentExecutionModeHeaderNames.Simulator);

        InsightDensityGateOptions effective = resolver.Resolve();

        effective.EnableLlmJudge.Should().BeFalse("simulator forces judge off regardless of tenant opt-in");
        host.EnableLlmJudge.Should().BeFalse();
    }

    private static InsightDensityGateOptionsResolver CreateResolver(
        InsightDensityGateOptions hostOptions,
        IScopeContextProvider scopeContext,
        InMemoryTenantSettingsRepository settings,
        string executionMode)
    {
        return new InsightDensityGateOptionsResolver(
            Options.Create(hostOptions),
            scopeContext,
            settings,
            new FixedEffectiveAgentExecutionModeAccessor(executionMode));
    }

    private sealed class FixedScopeContextProvider(ScopeContext scope) : IScopeContextProvider
    {
        public ScopeContext GetCurrentScope() => scope;
    }
}
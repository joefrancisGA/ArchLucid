using ArchLucid.Application.Findings;
using ArchLucid.Application.Tests.Support;
using ArchLucid.Core.Findings;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Tenancy;
using ArchLucid.Persistence.Tenancy;

using FluentAssertions;

using Microsoft.Extensions.Options;

using Moq;

namespace ArchLucid.Application.Tests.Findings;

[Trait("Category", "Unit")]
public sealed class PortfolioRecurrenceFindingOptionsResolverTests
{
    [Fact]
    public void Resolve_returns_host_clone_when_tenant_scope_is_missing()
    {
        PortfolioRecurrenceFindingOptions host = new()
        {
            Enabled = false,
            MaxFindings = 7,
        };

        PortfolioRecurrenceFindingOptionsResolver resolver = new(
            Options.Create(host),
            new FixedScopeContextProvider(new ScopeContext { TenantId = Guid.Empty }),
            new InMemoryTenantSettingsRepository());

        PortfolioRecurrenceFindingOptions effective = resolver.Resolve();

        effective.Enabled.Should().BeFalse();
        effective.MaxFindings.Should().Be(7);
    }

    [Fact]
    public async Task Resolve_ignores_unparseable_tenant_setting()
    {
        Guid tenantId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        InMemoryTenantSettingsRepository settings = new();
        await settings.UpsertAsync(
            tenantId,
            TenantSettingKeys.FindingsPortfolioRecurrenceEnabled,
            "not-bool",
            CancellationToken.None);

        PortfolioRecurrenceFindingOptions host = new() { Enabled = true, MinSystemCountToReport = 4 };
        PortfolioRecurrenceFindingOptionsResolver resolver = new(
            Options.Create(host),
            new FixedScopeContextProvider(new ScopeContext { TenantId = tenantId }),
            settings);

        PortfolioRecurrenceFindingOptions effective = resolver.Resolve();

        effective.Enabled.Should().BeTrue();
        effective.MinSystemCountToReport.Should().Be(4);
    }

    [Fact]
    public async Task Resolve_leaves_host_options_instance_unchanged()
    {
        Guid tenantId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
        InMemoryTenantSettingsRepository settings = new();
        await settings.UpsertAsync(
            tenantId,
            TenantSettingKeys.FindingsPortfolioRecurrenceEnabled,
            "false",
            CancellationToken.None);

        PortfolioRecurrenceFindingOptions host = new() { Enabled = true };
        PortfolioRecurrenceFindingOptionsResolver resolver = new(
            Options.Create(host),
            new FixedScopeContextProvider(new ScopeContext { TenantId = tenantId }),
            settings);

        PortfolioRecurrenceFindingOptions effective = resolver.Resolve();

        effective.Enabled.Should().BeFalse();
        host.Enabled.Should().BeTrue("resolver clones host options instead of mutating IOptions.Value");
    }

    private sealed class FixedScopeContextProvider(ScopeContext scope) : IScopeContextProvider
    {
        public ScopeContext GetCurrentScope() => scope;
    }
}
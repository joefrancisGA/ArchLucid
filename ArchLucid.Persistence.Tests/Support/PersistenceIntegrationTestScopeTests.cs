using ArchLucid.Core.Scoping;

using FluentAssertions;

namespace ArchLucid.Persistence.Tests.Support;

[Trait("Category", "Unit")]
public sealed class PersistenceIntegrationTestScopeTests
{
    [Fact]
    public void Empty_provider_returns_default_empty_scope_triple()
    {
        ScopeContext scope = PersistenceIntegrationTestScope.Empty.GetCurrentScope();

        scope.TenantId.Should().Be(Guid.Empty);
        scope.WorkspaceId.Should().Be(Guid.Empty);
        scope.ProjectId.Should().Be(Guid.Empty);
        PersistenceIntegrationTestScope.Empty.ResolveCurrentScope().Tenant.Source.Should().Be(ScopeSource.Default);
    }
}
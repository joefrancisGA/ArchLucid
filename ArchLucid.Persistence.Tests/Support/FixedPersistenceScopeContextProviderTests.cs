using ArchLucid.Core.Scoping;

using FluentAssertions;

namespace ArchLucid.Persistence.Tests.Support;

[Trait("Category", "Unit")]
public sealed class FixedPersistenceScopeContextProviderTests
{
    [Fact]
    public void Constructor_rejects_null_scope()
    {
        Action act = () => new FixedPersistenceScopeContextProvider(null!);

        act.Should().Throw<ArgumentNullException>().WithParameterName("scope");
    }

    [Fact]
    public void GetCurrentScope_returns_configured_triple()
    {
        ScopeContext scope = new()
        {
            TenantId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
            WorkspaceId = Guid.Parse("22222222-2222-2222-2222-222222222222"),
            ProjectId = Guid.Parse("33333333-3333-3333-3333-333333333333"),
        };

        FixedPersistenceScopeContextProvider sut = new(scope);

        sut.GetCurrentScope().Should().BeEquivalentTo(scope);
        ScopeResolution resolution = sut.ResolveCurrentScope();
        resolution.Tenant.Source.Should().Be(ScopeSource.Ambient);
        resolution.Workspace.Source.Should().Be(ScopeSource.Ambient);
        resolution.Project.Source.Should().Be(ScopeSource.Ambient);
    }
}
using ArchLucid.Core.Scoping;

using FluentAssertions;

namespace ArchLucid.Persistence.Tests.Support;

[Trait("Category", "Unit")]
public sealed class MutableScopeContextProviderTests
{
    [Fact]
    public void Default_current_scope_is_empty_triple()
    {
        MutableScopeContextProvider sut = new();

        ScopeContext scope = sut.GetCurrentScope();

        scope.TenantId.Should().Be(Guid.Empty);
        scope.WorkspaceId.Should().Be(Guid.Empty);
        scope.ProjectId.Should().Be(Guid.Empty);
    }

    [Fact]
    public void GetCurrentScope_reflects_mutable_current_triple()
    {
        MutableScopeContextProvider sut = new();
        ScopeContext first = new()
        {
            TenantId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
            WorkspaceId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
            ProjectId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc"),
        };

        sut.Current = first;
        sut.GetCurrentScope().Should().BeEquivalentTo(first);

        ScopeContext second = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid(),
        };

        sut.Current = second;
        sut.GetCurrentScope().TenantId.Should().Be(second.TenantId);
        sut.ResolveCurrentScope().Workspace.Source.Should().Be(ScopeSource.Ambient);
    }
}
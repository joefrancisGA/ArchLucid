using ArchLucid.ContextIngestion.Models;
using ArchLucid.ContextIngestion.Repositories;
using ArchLucid.Core.Scoping;

using FluentAssertions;

using Moq;

namespace ArchLucid.ContextIngestion.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class InMemoryContextSnapshotRepositoryScopeTests
{
    [Fact]
    public async Task GetLatestAsync_does_not_return_snapshot_saved_by_different_tenant_for_same_project()
    {
        ScopeContext currentScope = new()
        {
            TenantId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
            WorkspaceId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
            ProjectId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc"),
        };

        Mock<IScopeContextProvider> scopeProvider = new();
        scopeProvider
            .Setup(provider => provider.GetCurrentScope())
            .Returns(() => currentScope);

        InMemoryContextSnapshotRepository repository = new(scopeProvider.Object);
        ContextSnapshot snapshot = new()
        {
            SnapshotId = Guid.NewGuid(),
            RunId = Guid.NewGuid(),
            ProjectId = "shared-project",
            CreatedUtc = DateTime.UtcNow,
        };

        await repository.SaveAsync(snapshot, CancellationToken.None);

        currentScope = new ScopeContext
        {
            TenantId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd"),
            WorkspaceId = currentScope.WorkspaceId,
            ProjectId = currentScope.ProjectId,
        };

        ContextSnapshot? latest = await repository.GetLatestAsync("shared-project", CancellationToken.None);

        latest.Should().BeNull();
    }

    [Fact]
    public async Task GetLatestAsync_returns_snapshot_when_scope_matches_save_scope()
    {
        ScopeContext currentScope = new()
        {
            TenantId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
            WorkspaceId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
            ProjectId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc"),
        };

        Mock<IScopeContextProvider> scopeProvider = new();
        scopeProvider
            .Setup(provider => provider.GetCurrentScope())
            .Returns(() => currentScope);

        InMemoryContextSnapshotRepository repository = new(scopeProvider.Object);
        Guid snapshotId = Guid.NewGuid();
        ContextSnapshot snapshot = new()
        {
            SnapshotId = snapshotId,
            RunId = Guid.NewGuid(),
            ProjectId = "shared-project",
            CreatedUtc = DateTime.UtcNow,
        };

        await repository.SaveAsync(snapshot, CancellationToken.None);

        ContextSnapshot? latest = await repository.GetLatestAsync("shared-project", CancellationToken.None);

        latest.Should().NotBeNull();
        latest!.SnapshotId.Should().Be(snapshotId);
    }

    [Fact]
    public async Task GetLatestAsync_does_not_return_unscoped_snapshot_to_scoped_reader()
    {
        ScopeContext currentScope = new();

        Mock<IScopeContextProvider> scopeProvider = new();
        scopeProvider
            .Setup(provider => provider.GetCurrentScope())
            .Returns(() => currentScope);

        InMemoryContextSnapshotRepository repository = new(scopeProvider.Object);
        ContextSnapshot snapshot = new()
        {
            SnapshotId = Guid.NewGuid(),
            RunId = Guid.NewGuid(),
            ProjectId = "shared-project",
            CreatedUtc = DateTime.UtcNow,
        };

        await repository.SaveAsync(snapshot, CancellationToken.None);

        currentScope = new ScopeContext
        {
            TenantId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd"),
            WorkspaceId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
            ProjectId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc"),
        };

        ContextSnapshot? latest = await repository.GetLatestAsync("shared-project", CancellationToken.None);

        latest.Should().BeNull();
    }

    [Fact]
    public async Task GetByIdAsync_does_not_return_unscoped_snapshot_to_scoped_reader()
    {
        ScopeContext currentScope = new();

        Mock<IScopeContextProvider> scopeProvider = new();
        scopeProvider
            .Setup(provider => provider.GetCurrentScope())
            .Returns(() => currentScope);

        InMemoryContextSnapshotRepository repository = new(scopeProvider.Object);
        ContextSnapshot snapshot = new()
        {
            SnapshotId = Guid.NewGuid(),
            RunId = Guid.NewGuid(),
            ProjectId = "shared-project",
            CreatedUtc = DateTime.UtcNow,
        };

        await repository.SaveAsync(snapshot, CancellationToken.None);

        currentScope = new ScopeContext
        {
            TenantId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd"),
            WorkspaceId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
            ProjectId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc"),
        };

        ContextSnapshot? byId = await repository.GetByIdAsync(
            currentScope.ToReadScope(),
            snapshot.SnapshotId,
            CancellationToken.None);

        byId.Should().BeNull();
    }
}

using ArchLucid.Contracts.Persistence.ApprovedArchitectureRegistry;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Data.Repositories;
using ArchLucid.Persistence.Tests.Support;

namespace ArchLucid.Persistence.Tests.Contracts;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public abstract class ApprovedArchitectureRegistryRepositoryContractTests
{
    protected abstract IApprovedArchitectureRegistryRepository CreateRepository();

    [Fact]
    public async Task Create_ListAsync_returns_entry_for_scope()
    {
        IApprovedArchitectureRegistryRepository repo = CreateRepository();
        ScopeContext scope = ArchitectureCommitTestSeed.AsScopeContext();
        DateTime now = TimeProvider.System.GetUtcNow().UtcDateTime;

        ApprovedArchitectureRegistryEntry entry = new()
        {
            EntryId = Guid.NewGuid(),
            DisplayName = "Golden SQL",
            TechnologyName = "Azure SQL Database",
            Status = ApprovedArchitectureRegistryEntryStatus.Approved,
            CreatedUtc = now,
            UpdatedUtc = now,
        };

        await repo.CreateAsync(scope, entry, CancellationToken.None);

        IReadOnlyList<ApprovedArchitectureRegistryEntry> list = await repo.ListAsync(scope, CancellationToken.None);

        list.Should().ContainSingle();
        list[0].EntryId.Should().Be(entry.EntryId);
        list[0].DisplayName.Should().Be("Golden SQL");
    }

    [Fact]
    public async Task ListAsync_does_not_return_other_tenant_rows()
    {
        IApprovedArchitectureRegistryRepository repo = CreateRepository();
        ScopeContext scopeA = ArchitectureCommitTestSeed.AsScopeContext();
        ScopeContext scopeB = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = scopeA.WorkspaceId,
            ProjectId = scopeA.ProjectId,
        };

        DateTime now = TimeProvider.System.GetUtcNow().UtcDateTime;
        ApprovedArchitectureRegistryEntry entryA = new()
        {
            EntryId = Guid.NewGuid(),
            DisplayName = "Scope A",
            TechnologyName = "Entra ID",
            Status = ApprovedArchitectureRegistryEntryStatus.Approved,
            CreatedUtc = now,
            UpdatedUtc = now,
        };

        await repo.CreateAsync(scopeA, entryA, CancellationToken.None);

        IReadOnlyList<ApprovedArchitectureRegistryEntry> listB = await repo.ListAsync(scopeB, CancellationToken.None);

        listB.Should().BeEmpty();
    }

    [Fact]
    public async Task RetireAsync_marks_status_retired_without_deleting()
    {
        IApprovedArchitectureRegistryRepository repo = CreateRepository();
        ScopeContext scope = ArchitectureCommitTestSeed.AsScopeContext();
        DateTime now = TimeProvider.System.GetUtcNow().UtcDateTime;

        ApprovedArchitectureRegistryEntry entry = new()
        {
            EntryId = Guid.NewGuid(),
            DisplayName = "Retire me",
            TechnologyName = "PostgreSQL",
            Status = ApprovedArchitectureRegistryEntryStatus.Approved,
            CreatedUtc = now,
            UpdatedUtc = now,
        };

        await repo.CreateAsync(scope, entry, CancellationToken.None);

        bool retired = await repo.RetireAsync(scope, entry.EntryId, now.AddMinutes(1), CancellationToken.None);

        retired.Should().BeTrue();

        IReadOnlyList<ApprovedArchitectureRegistryEntry> list = await repo.ListAsync(scope, CancellationToken.None);

        list.Should().ContainSingle();
        list[0].Status.Should().Be(ApprovedArchitectureRegistryEntryStatus.Retired);
    }

    [Fact]
    public async Task GetByEntryIdAsync_cross_scope_returns_null()
    {
        IApprovedArchitectureRegistryRepository repo = CreateRepository();
        ScopeContext scopeA = ArchitectureCommitTestSeed.AsScopeContext();
        ScopeContext scopeB = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = scopeA.WorkspaceId,
            ProjectId = scopeA.ProjectId,
        };

        DateTime now = TimeProvider.System.GetUtcNow().UtcDateTime;
        Guid entryId = Guid.NewGuid();
        ApprovedArchitectureRegistryEntry entry = new()
        {
            EntryId = entryId,
            DisplayName = "Private",
            TechnologyName = "Redis",
            Status = ApprovedArchitectureRegistryEntryStatus.Approved,
            CreatedUtc = now,
            UpdatedUtc = now,
        };

        await repo.CreateAsync(scopeA, entry, CancellationToken.None);

        ApprovedArchitectureRegistryEntry? fetched = await repo.GetByEntryIdAsync(scopeB, entryId, CancellationToken.None);

        fetched.Should().BeNull();
    }
}

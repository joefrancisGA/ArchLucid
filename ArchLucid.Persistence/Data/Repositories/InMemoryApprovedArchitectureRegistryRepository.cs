using ArchLucid.Contracts.Persistence.ApprovedArchitectureRegistry;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;

namespace ArchLucid.Persistence.Data.Repositories;

/// <summary>
///     Thread-safe in-memory <see cref="IApprovedArchitectureRegistryRepository" /> for tests and no-SQL local runs.
/// </summary>
public sealed class InMemoryApprovedArchitectureRegistryRepository : IApprovedArchitectureRegistryRepository
{
    private readonly Lock _gate = new();
    private readonly List<ApprovedArchitectureRegistryEntry> _items = [];

    public Task<bool> CreateAsync(
        ScopeContext scope,
        ApprovedArchitectureRegistryEntry entry,
        CancellationToken cancellationToken,
        IArchLucidUnitOfWork? unitOfWork = null)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(entry);
        cancellationToken.ThrowIfCancellationRequested();

        ApprovedArchitectureRegistryEntry row = Clone(entry);
        row.TenantId = scope.TenantId;
        row.WorkspaceId = scope.WorkspaceId;
        row.ProjectId = scope.ProjectId;

        lock (_gate)
        {
            if (_items.Any(existing => existing.EntryId == row.EntryId))
                return Task.FromResult(false);

            _items.Add(row);

            return Task.FromResult(true);
        }
    }

    public Task<IReadOnlyList<ApprovedArchitectureRegistryEntry>> ListAsync(
        ScopeContext scope,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scope);
        cancellationToken.ThrowIfCancellationRequested();

        lock (_gate)
        {
            List<ApprovedArchitectureRegistryEntry> list = _items
                .Where(e => e.TenantId == scope.TenantId
                            && e.WorkspaceId == scope.WorkspaceId
                            && e.ProjectId == scope.ProjectId)
                .OrderBy(e => e.CreatedUtc)
                .ThenBy(e => e.EntryId)
                .Select(Clone)
                .ToList();

            return Task.FromResult<IReadOnlyList<ApprovedArchitectureRegistryEntry>>(list);
        }
    }

    public Task<ApprovedArchitectureRegistryEntry?> GetByEntryIdAsync(
        ScopeContext scope,
        Guid entryId,
        CancellationToken cancellationToken,
        IArchLucidUnitOfWork? unitOfWork = null)
    {
        ArgumentNullException.ThrowIfNull(scope);
        cancellationToken.ThrowIfCancellationRequested();

        lock (_gate)
        {
            ApprovedArchitectureRegistryEntry? match = _items.FirstOrDefault(e =>
                e.EntryId == entryId
                && e.TenantId == scope.TenantId
                && e.WorkspaceId == scope.WorkspaceId
                && e.ProjectId == scope.ProjectId);

            return Task.FromResult(match is null ? null : Clone(match));
        }
    }

    public Task<bool> RetireAsync(
        ScopeContext scope,
        Guid entryId,
        DateTime updatedUtc,
        CancellationToken cancellationToken,
        IArchLucidUnitOfWork? unitOfWork = null)
    {
        ArgumentNullException.ThrowIfNull(scope);
        cancellationToken.ThrowIfCancellationRequested();

        lock (_gate)
        {
            int index = _items.FindIndex(e =>
                e.EntryId == entryId
                && e.TenantId == scope.TenantId
                && e.WorkspaceId == scope.WorkspaceId
                && e.ProjectId == scope.ProjectId);

            if (index < 0 || _items[index].Status == ApprovedArchitectureRegistryEntryStatus.Retired)
                return Task.FromResult(false);

            ApprovedArchitectureRegistryEntry updated = Clone(_items[index]);
            updated.Status = ApprovedArchitectureRegistryEntryStatus.Retired;
            updated.UpdatedUtc = updatedUtc;
            _items[index] = updated;

            return Task.FromResult(true);
        }
    }

    private static ApprovedArchitectureRegistryEntry Clone(ApprovedArchitectureRegistryEntry source) => new()
    {
        EntryId = source.EntryId,
        TenantId = source.TenantId,
        WorkspaceId = source.WorkspaceId,
        ProjectId = source.ProjectId,
        DisplayName = source.DisplayName,
        Summary = source.Summary,
        TechnologyName = source.TechnologyName,
        Status = source.Status,
        CreatedUtc = source.CreatedUtc,
        UpdatedUtc = source.UpdatedUtc,
    };
}

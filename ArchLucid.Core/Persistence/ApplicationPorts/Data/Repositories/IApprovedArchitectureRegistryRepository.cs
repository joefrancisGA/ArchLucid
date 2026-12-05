using ArchLucid.Contracts.Persistence.ApprovedArchitectureRegistry;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;

namespace ArchLucid.Persistence.Data.Repositories;

/// <summary>Persistence contract for <c>dbo.ApprovedArchitectureRegistryEntries</c>.</summary>
public interface IApprovedArchitectureRegistryRepository
{
    /// <summary>Returns true only when the entry was inserted.</summary>
    Task<bool> CreateAsync(
        ScopeContext scope,
        ApprovedArchitectureRegistryEntry entry,
        CancellationToken cancellationToken,
        IArchLucidUnitOfWork? unitOfWork = null);

    Task<IReadOnlyList<ApprovedArchitectureRegistryEntry>> ListAsync(
        ScopeContext scope,
        CancellationToken cancellationToken);

    Task<ApprovedArchitectureRegistryEntry?> GetByEntryIdAsync(
        ScopeContext scope,
        Guid entryId,
        CancellationToken cancellationToken,
        IArchLucidUnitOfWork? unitOfWork = null);

    /// <summary>Returns true only when the scoped entry transitions to retired.</summary>
    Task<bool> RetireAsync(
        ScopeContext scope,
        Guid entryId,
        DateTime updatedUtc,
        CancellationToken cancellationToken,
        IArchLucidUnitOfWork? unitOfWork = null);
}

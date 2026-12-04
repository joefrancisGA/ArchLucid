using ArchLucid.Contracts.Persistence.ApprovedArchitectureRegistry;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Persistence.Data.Repositories;

/// <summary>Persistence contract for <c>dbo.ApprovedArchitectureRegistryEntries</c>.</summary>
public interface IApprovedArchitectureRegistryRepository
{
    Task CreateAsync(
        ScopeContext scope,
        ApprovedArchitectureRegistryEntry entry,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<ApprovedArchitectureRegistryEntry>> ListAsync(
        ScopeContext scope,
        CancellationToken cancellationToken);

    Task<ApprovedArchitectureRegistryEntry?> GetByEntryIdAsync(
        ScopeContext scope,
        Guid entryId,
        CancellationToken cancellationToken);

    Task<bool> RetireAsync(
        ScopeContext scope,
        Guid entryId,
        DateTime updatedUtc,
        CancellationToken cancellationToken);
}

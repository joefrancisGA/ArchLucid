namespace ArchLucid.Persistence.Data.Repositories;

/// <summary>Reads and writes <c>dbo.AdvisoryDraftOperations</c> for tenant-scoped advisory draft async ops (DR-14).</summary>
public interface IAdvisoryDraftOperationRepository
{
    /// <summary>Returns the operation for the scope/id pair, or null when no row exists.</summary>
    Task<AdvisoryDraftOperationRow?> GetAsync(
        Guid tenantId,
        Guid workspaceId,
        Guid projectId,
        Guid operationId,
        CancellationToken cancellationToken);

    /// <summary>
    ///     Inserts a pending row. Returns <see langword="false" /> when the operation id already exists
    ///     (idempotent create — replica-safe unique key).
    /// </summary>
    Task<bool> TryInsertPendingAsync(
        AdvisoryDraftOperationRow row,
        CancellationToken cancellationToken);

    /// <summary>
    ///     Atomically updates an existing nonterminal row. An already succeeded, failed, or canceled row is unchanged.
    /// </summary>
    Task UpdateAsync(
        AdvisoryDraftOperationRow row,
        CancellationToken cancellationToken);
}

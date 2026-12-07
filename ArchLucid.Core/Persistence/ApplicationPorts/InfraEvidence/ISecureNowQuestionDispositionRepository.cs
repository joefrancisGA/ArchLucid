using System.Data;

namespace ArchLucid.Persistence.InfraEvidence;

public interface ISecureNowQuestionDispositionRepository
{
    Task<IReadOnlyList<SecureNowQuestionDispositionRecord>> ListByTenantAndSubscriptionAsync(
        Guid tenantId,
        string subscriptionId,
        CancellationToken cancellationToken = default);

    Task<SecureNowQuestionDispositionRecord?> TryGetByIdentityAsync(
        Guid tenantId,
        string subscriptionId,
        string resourceId,
        string questionKey,
        CancellationToken cancellationToken = default);

    /// <summary>
    ///     Upserts a disposition row with optimistic concurrency on audit entry count.
    /// </summary>
    /// <remarks>
    ///     Optional <paramref name="connection" /> / <paramref name="transaction" /> must be provided as a pair.
    ///     When both are set, SQL enlists into the caller's unit of work and does not self-begin or self-commit.
    /// </remarks>
    Task<bool> TryUpsertAsync(
        SecureNowQuestionDispositionRecord record,
        int? expectedAuditEntryCount,
        CancellationToken cancellationToken = default,
        IDbConnection? connection = null,
        IDbTransaction? transaction = null);
}

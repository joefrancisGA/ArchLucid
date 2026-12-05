using System.Data;

using ArchLucid.Core.Persistence.ApplicationPorts.Coordination;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Persistence.Orchestration;

/// <summary>Transactional-style queue for deferred authority pipeline continuation after the run header commits.</summary>
/// <remarks>Claims and actionable counts honor any explicit coordinates on the ambient drain scope.</remarks>
public interface IAuthorityPipelineWorkRepository : IRecoverableOutboxRepository<AuthorityPipelineWorkOutboxEntry>
{
    Task EnqueueAsync(
        Guid runId,
        Guid tenantId,
        Guid workspaceId,
        Guid projectId,
        string payloadJson,
        CancellationToken cancellationToken = default);

    /// <summary>
    ///     Enqueues inside an existing SQL transaction so the outbox row commits with the authority run header UOW.
    /// </summary>
    Task EnqueueAsync(
        Guid runId,
        Guid tenantId,
        Guid workspaceId,
        Guid projectId,
        string payloadJson,
        IDbConnection connection,
        IDbTransaction transaction,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns the original retained payload only when the scoped run has exactly one work row.
    /// Includes dead-lettered rows. Does not claim, alter, or requeue work.
    /// </summary>
    Task<string?> ReadUniqueRetainedPayloadAsync(ProjectScopeKey scope, Guid runId, CancellationToken cancellationToken);

    /// <summary>Reopens exactly one unchanged, unprocessed dead letter in the caller's run transaction.</summary>
    Task<bool> TryReopenDeadLetterAsync(ProjectScopeKey scope, Guid runId, string retainedPayload,
        IDbConnection connection, IDbTransaction transaction, CancellationToken cancellationToken);

    /// <summary>Rows awaiting completion (excluding dead-letter rows).</summary>
    Task<long> CountPendingAsync(CancellationToken cancellationToken = default);

    /// <summary>Rows eligible for dequeue right now (mirrors dequeue filter).</summary>
    Task<long> CountActionablePendingAsync(CancellationToken cancellationToken = default);

    /// <summary>Unprocessed poison rows promoted after retry exhaustion.</summary>
    Task<long> CountDeadLetteredAsync(CancellationToken cancellationToken = default);
}

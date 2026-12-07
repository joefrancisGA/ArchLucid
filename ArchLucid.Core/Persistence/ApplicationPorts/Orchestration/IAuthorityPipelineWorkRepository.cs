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
    Task<bool> TryReopenDeadLetterAsync(ProjectScopeKey scope, Guid runId, string retainedPayload, int generation,
        IDbConnection connection, IDbTransaction transaction, CancellationToken cancellationToken);

    /// <summary>Identifies a durable retry operation, including a terminal delivery whose run still has that generation.</summary>
    Task<bool> HasBoundManualRetryOperationAsync(ProjectScopeKey scope, Guid runId, int generation, CancellationToken ct) =>
        Task.FromResult(false);

    /// <summary>Checks the claimed delivery and run generation, taking the publication lock when enlisted.</summary>
    Task<bool> CanContinueManualRetryAsync(ProjectScopeKey scope, AuthorityPipelineWorkOutboxEntry entry,
        IDbConnection? connection, IDbTransaction? transaction, CancellationToken ct, Guid? pendingManifest = null) =>
        Task.FromResult(false);

    /// <summary>Serializes cancellation with publication on the scoped run row.</summary>
    Task<AuthorityManualRetryCancellation> TryCancelManualRetryAsync(ProjectScopeKey scope, Guid runId,
        string failureReason, DateTime completedUtc, CancellationToken ct) =>
        Task.FromResult(AuthorityManualRetryCancellation.NotOwned);

    /// <summary>Applies an acknowledgment, backoff or dead letter only to the observed fenced delivery.</summary>
    Task<bool> FinishManualRetryDeliveryAsync(AuthorityPipelineWorkOutboxEntry entry, DateTime? nextAttemptUtc,
        string? error, CancellationToken ct, string? terminalRunFailure = null) => Task.FromResult(false);

    /// <summary>Rows awaiting completion (excluding dead-letter rows).</summary>
    Task<long> CountPendingAsync(CancellationToken cancellationToken = default);

    /// <summary>Rows eligible for dequeue right now (mirrors dequeue filter).</summary>
    Task<long> CountActionablePendingAsync(CancellationToken cancellationToken = default);

    /// <summary>Unprocessed poison rows promoted after retry exhaustion.</summary>
    Task<long> CountDeadLetteredAsync(CancellationToken cancellationToken = default);
}

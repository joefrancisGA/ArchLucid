using System.Data;

using ArchLucid.Contracts.Common;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Models;

namespace ArchLucid.Persistence.Interfaces;

// ReSharper disable InvalidXmlDocComment
/// <summary>
///     Persistence contract for <see cref="RunRecord" /> — the root authority run entity that
///     anchors every snapshot, manifest, trace, and artifact bundle for an architecture run.
/// </summary>
/// <remarks>
///     The optional <paramref name="connection" /> and <paramref name="transaction" /> overloads on write
///     methods allow callers to enlist the operation inside an existing ambient transaction.
///     When omitted, each method opens its own connection.
/// </remarks>
/// // ReSharper enable InvalidXmlDocComment
public interface IRunRepository
{
    /// <summary>
    ///     Inserts or replaces the <see cref="RunRecord" />. Callers may pass an existing
    ///     <paramref name="connection" /> and <paramref name="transaction" /> to participate
    ///     in a multi-statement transaction.
    /// </summary>
    /// <param name="run">The run to persist.</param>
    /// <param name="ct">Propagates notification that the operation should be canceled.</param>
    /// <param name="connection">Optional open connection to reuse.</param>
    /// <param name="transaction">Optional transaction to enlist in.</param>
    Task SaveAsync(
        RunRecord run,
        CancellationToken ct,
        IDbConnection? connection = null,
        IDbTransaction? transaction = null);

    /// <summary>
    ///     Returns the run with the given <paramref name="runId" /> within <paramref name="scope" />,
    ///     or <see langword="null" /> when not found or outside the caller's scope.
    /// </summary>
    /// <param name="scope">Tenant/workspace/project boundary for the lookup.</param>
    /// <param name="runId">Primary key of the run.</param>
    /// <param name="ct">Propagates notification that the operation should be canceled.</param>
    Task<RunRecord?> GetByIdAsync(ScopeContext scope, Guid runId, CancellationToken ct);

    /// <summary>
    ///     Returns the run with the given <paramref name="runId" /> within <paramref name="scope" />, including archived
    ///     rows, or <see langword="null" /> when not found or outside the caller's scope.
    /// </summary>
    Task<RunRecord?> GetByIdIncludingArchivedAsync(ScopeContext scope, Guid runId, CancellationToken ct);

    /// <summary>
    ///     Admin / diagnostic use: loads a run by primary key without tenant/workspace scope filtering (non-archived rows
    ///     only). Callers must enforce <c>AdminAuthority</c> (or equivalent) at the HTTP boundary.
    /// </summary>
    Task<RunRecord?> GetByRunIdAdminAsync(Guid runId, CancellationToken ct);

    /// <summary>
    ///     Latest non-archived run for <paramref name="authorityProjectSlug" /> in <paramref name="scope" /> that has a
    ///     <see cref="RunRecord.GraphSnapshotId" /> and whose <see cref="RunRecord.CreatedUtc" /> is on or before
    ///     <paramref name="asOfUtc" />.
    /// </summary>
    Task<RunRecord?> GetLatestWithGraphAtOrBeforeAsync(
        ScopeContext scope,
        string authorityProjectSlug,
        DateTime asOfUtc,
        CancellationToken ct);

    /// <summary>
    ///     Latest non-archived committed run for <paramref name="projectId" /> within <paramref name="scope" />,
    ///     ordered by linked golden-manifest <c>CreatedUtc</c> descending (SQL <c>TOP 1</c> join).
    ///     In-memory approximates with <see cref="RunRecord.CompletedUtc"/> when a golden manifest id is present.
    /// </summary>
    Task<Guid?> GetLatestCommittedRunIdByManifestCreatedUtcAsync(
        ScopeContext scope,
        string projectId,
        CancellationToken ct);

    /// <summary>
    ///     Most recent non-archived committed run for <paramref name="projectId" /> strictly before
    ///     <paramref name="currentRunId" /> in <see cref="RunRecord.CreatedUtc" /> / run-id order (matches dashboard list
    ///     ordering).
    /// </summary>
    Task<Guid?> GetPriorCommittedRunIdBeforeCurrentAsync(
        ScopeContext scope,
        string projectId,
        Guid currentRunId,
        DateTime currentCreatedUtc,
        CancellationToken ct);

    /// <summary>
    ///     Most recent committed run for <paramref name="architectureId" /> strictly before
    ///     <paramref name="currentRunId" /> in created order.
    /// </summary>
    Task<Guid?> GetPriorCommittedRunIdForArchitectureBeforeCurrentAsync(
        ScopeContext scope,
        Guid architectureId,
        Guid currentRunId,
        DateTime currentCreatedUtc,
        CancellationToken ct);

    /// <summary>
    ///     Committed run for <paramref name="architectureId" /> whose <see cref="RunRecord.GoldenManifestId" />
    ///     matches <paramref name="goldenManifestId" />, excluding <paramref name="excludeRunId" /> when set.
    /// </summary>
    Task<Guid?> GetCommittedRunIdByGoldenManifestIdAsync(
        ScopeContext scope,
        Guid architectureId,
        Guid goldenManifestId,
        Guid excludeRunId,
        CancellationToken ct);

    /// <summary>
    ///     Clears <see cref="RunRecord.GraphSnapshotId" /> on active runs for <paramref name="architectureId" />
    ///     that have neither findings nor a sealed manifest. Returns the IDs of the affected runs.
    /// </summary>
    Task<IReadOnlyList<Guid>> ClearGraphSnapshotForArchitectureAsync(
        ScopeContext scope,
        Guid architectureId,
        CancellationToken ct);

    /// <summary>
    ///     Latest non-archived run id for <paramref name="architectureId" /> (created order, newest first).
    /// </summary>
    Task<Guid?> GetLatestRunIdForArchitectureAsync(
        ScopeContext scope,
        Guid architectureId,
        CancellationToken ct);

    /// <summary>
    ///     Latest committed run id for <paramref name="architectureVersionId" /> within <paramref name="scope" />.
    /// </summary>
    Task<Guid?> GetLatestCommittedRunIdByArchitectureVersionIdAsync(
        ScopeContext scope,
        Guid architectureVersionId,
        CancellationToken ct);

    /// <summary>
    ///     Returns up to <paramref name="take" /> runs for <paramref name="projectId" /> within
    ///     <paramref name="scope" />, ordered by <c>CreatedUtc</c> descending (newest first).
    /// </summary>
    /// <param name="scope">Tenant/workspace/project boundary for the query.</param>
    /// <param name="projectId">Project slug or identifier to filter by.</param>
    /// <param name="take">Maximum number of rows to return.</param>
    /// <param name="ct">Propagates notification that the operation should be canceled.</param>
    Task<IReadOnlyList<RunRecord>> ListByProjectAsync(ScopeContext scope, string projectId, int take,
        CancellationToken ct);

    /// <summary>
    ///     Stable keyset page of runs for <paramref name="projectId" /> within <paramref name="scope" />, newest first.
    ///     Pass both <paramref name="cursorCreatedUtc" /> and <paramref name="cursorRunId" /> after the last item of the
    ///     previous page; both <see langword="null" /> means the first page (no OFFSET).
    /// </summary>
    Task<RunListPage> ListByProjectKeysetAsync(
        ScopeContext scope,
        string projectId,
        DateTime? cursorCreatedUtc,
        Guid? cursorRunId,
        int take,
        CancellationToken ct);

    /// <summary>
    ///     Returns up to <paramref name="take" /> runs in <paramref name="scope" /> (all project slugs), ordered by
    ///     <c>CreatedUtc</c> descending. Excludes archived rows.
    /// </summary>
    Task<IReadOnlyList<RunRecord>> ListRecentInScopeAsync(ScopeContext scope, int take, CancellationToken ct);

    /// <summary>
    ///     Stable keyset page within <paramref name="scope" /> (all project slugs), newest first — see
    ///     <see cref="ListByProjectKeysetAsync" /> for cursor semantics.
    /// </summary>
    Task<RunListPage> ListRecentInScopeKeysetAsync(
        ScopeContext scope,
        DateTime? cursorCreatedUtc,
        Guid? cursorRunId,
        int take,
        CancellationToken ct);

    /// <summary>
    ///     Returns up to <paramref name="limit" /> runs in <paramref name="scope" /> after skipping
    ///     <paramref name="offset" /> rows, ordered by <c>CreatedUtc</c> descending. Excludes archived rows.
    /// </summary>
    Task<RunListPage> ListRecentInScopeOffsetAsync(
        ScopeContext scope,
        int offset,
        int limit,
        CancellationToken ct);

    /// <summary>
    ///     Applies an update to an existing run row. Callers may pass an existing
    ///     <paramref name="connection" /> and <paramref name="transaction" /> to participate
    ///     in a multi-statement transaction.
    /// </summary>
    /// <param name="run">The run with updated field values.</param>
    /// <param name="ct">Propagates notification that the operation should be canceled.</param>
    /// <param name="connection">Optional open connection to reuse.</param>
    /// <param name="transaction">Optional transaction to enlist in.</param>
    Task UpdateAsync(
        RunRecord run,
        CancellationToken ct,
        IDbConnection? connection = null,
        IDbTransaction? transaction = null);

    /// <summary>
    ///     Narrow lifecycle write after the authority pipeline seals a golden manifest: sets
    ///     <see cref="ArchitectureRunStatus.Committed" /> and <see cref="RunRecord.CompletedUtc" /> without
    ///     rewriting TB-310 evidence-anchor columns (full <see cref="UpdateAsync" /> would re-compare anchors).
    ///     Fails if no active run in the requested scope can be updated.
    /// </summary>
    Task MarkAuthorityPipelineCommittedAsync(
        ScopeContext scope,
        Guid runId,
        Guid goldenManifestId,
        DateTime completedUtc,
        CancellationToken ct,
        IDbConnection? connection = null,
        IDbTransaction? transaction = null);

    /// <summary>Evicts run details and lists after the caller commits an externally managed lifecycle promotion.</summary>
    Task EvictCachedRunAsync(ScopeContext scope, Guid runId, CancellationToken ct) => Task.CompletedTask;

    /// <summary>
    ///     Sets <see cref="RunRecord.ArchivedUtc" /> for runs with <c>CreatedUtc</c> strictly before
    ///     <paramref name="cutoffUtc" />
    ///     that are not yet archived. Returns the count and scope keys for each archived row (for cache eviction).
    /// </summary>
    Task<RunArchiveBatchResult> ArchiveRunsCreatedBeforeAsync(DateTimeOffset cutoffUtc, CancellationToken ct);

    /// <summary>
    ///     Sets <see cref="RunRecord.ArchivedUtc" /> for runs in <paramref name="scope" /> with <c>CreatedUtc</c> strictly
    ///     before <paramref name="cutoffUtc" /> that are not yet archived.
    /// </summary>
    Task<RunArchiveBatchResult> ArchiveRunsCreatedBeforeForScopeAsync(
        ScopeContext scope,
        DateTimeOffset cutoffUtc,
        CancellationToken ct);

    /// <summary>
    ///     Soft-archives up to 100 runs by primary key. Missing or already-archived ids are reported in
    ///     <see cref="RunArchiveByIdsResult.Failed" /> without failing the whole operation.
    /// </summary>
    Task<RunArchiveByIdsResult> ArchiveRunsByIdsAsync(IReadOnlyList<Guid> runIds, CancellationToken ct);

    /// <summary>
    ///     Archives requested run IDs only if their tenant/workspace/project scope
    ///     matches at the point of mutation. Unlike the catalog-wide archival
    ///     method, this is suitable for scoped admin HTTP callers. Out-of-scope
    ///     IDs are reported as not found without revealing their existence.
    /// </summary>
    Task<RunArchiveByIdsResult> ArchiveRunsByIdsForScopeAsync(
        ScopeContext scope, IReadOnlyList<Guid> runIds, CancellationToken ct);

    /// <summary>
    ///     Archives an active run in the caller's scope only while it has no golden manifest.
    /// </summary>
    /// <remarks>
    ///     Optional <paramref name="connection" /> / <paramref name="transaction" /> must be provided as a pair
    ///     (<c>RequireBothOrNeither</c>). When both are set, the SQL implementation enlists into the caller's
    ///     unit of work and does not self-begin or self-commit. Caching wrappers skip mid-transaction eviction
    ///     for enlisted calls; the caller must evict after <c>CommitAsync</c>.
    /// </remarks>
    Task<RunArchiveByIdsResult> ArchiveUnsealedRunAsync(
        ScopeContext scope,
        Guid runId,
        CancellationToken ct,
        IDbConnection? connection = null,
        IDbTransaction? transaction = null);

    /// <summary>
    ///     Counts runs in <paramref name="scope" /> for <paramref name="architectureRequestId" /> that are not archived
    ///     and whose <see cref="RunRecord.LegacyRunStatus" /> is not terminal (<see cref="ArchitectureRunStatus.Committed" />
    ///     or <see cref="ArchitectureRunStatus.Failed" />).
    /// </summary>
    Task<int> CountActiveRunsForArchitectureRequestAsync(
        ScopeContext scope,
        string architectureRequestId,
        CancellationToken ct);

    /// <summary>
    ///     Returns <see langword="true" /> when <paramref name="scope" /> has at least one run row (any status) for
    ///     <paramref name="architectureRequestId" />.
    /// </summary>
    Task<bool> ExistsRunForArchitectureRequestInScopeAsync(
        ScopeContext scope,
        string architectureRequestId,
        CancellationToken ct);

    /// <summary>
    ///     Returns the most recently created run id in <paramref name="scope" /> linked to
    ///     <paramref name="architectureRequestId" />, or <see langword="null" /> when none exist.
    /// </summary>
    Task<Guid?> TryGetRepresentativeRunIdForArchitectureRequestInScopeAsync(
        ScopeContext scope,
        string architectureRequestId,
        CancellationToken ct);

    /// <summary>
    ///     Returns <see langword="true" /> when the workspace has at least one non-archived run whose
    ///     <see cref="RunRecord.ProjectId" /> matches <paramref name="systemName" /> case-insensitively and whose
    ///     <see cref="RunRecord.LegacyRunStatus" /> occupies the name (excludes terminal
    ///     <see cref="ArchLucid.Contracts.Common.ArchitectureRunStatus.Failed" /> and
    ///     <see cref="ArchLucid.Contracts.Common.ArchitectureRunStatus.ExecutionCompletedQualityRejected" />).
    /// </summary>
    /// <param name="excludeRunId">Optional run to ignore (async create stub or prior run on a replacement intake).</param>
    Task<bool> ExistsActiveRunWithSystemNameInWorkspaceAsync(
        ScopeContext scope,
        string systemName,
        Guid? excludeRunId = null,
        CancellationToken ct = default);

    /// <summary>
    ///     Hard-deletes up to <paramref name="batchSize" /> authority runs that are not committed (see
    ///     <see cref="ArchLucid.Contracts.Common.ArchitectureRunStatus.Committed" />) and whose <c>CreatedUtc</c> is strictly
    ///     before <paramref name="createdBeforeUtc" />, using <c>dbo.Archival_PurgeStaleUncommittedRunsBatch</c>.
    /// </summary>
    Task<RunStaleUncommittedPurgeBatchResult> HardDeleteStaleUncommittedRunsBatchAsync(
        DateTimeOffset createdBeforeUtc,
        int batchSize,
        CancellationToken ct);

    /// <summary>
    ///     Hard-deletes up to <paramref name="batchSize" /> runs with <c>IsSample = 1</c> via
    ///     <c>dbo.SampleRunPurgeBatch</c>, optionally scoped to <paramref name="tenantId" /> and/or
    ///     <paramref name="createdBeforeUtc" />.
    /// </summary>
    Task<RunSamplePurgeBatchResult> HardDeleteSampleRunsBatchAsync(
        Guid? tenantId,
        DateTimeOffset? createdBeforeUtc,
        int batchSize,
        CancellationToken ct);

    /// <summary>
    ///     Sets TB-112 run-level operator governance disposition columns on <c>dbo.Runs</c>.
    ///     Optional <paramref name="connection"/> / <paramref name="transaction"/> must be both null
    ///     (owned connection) or both non-null (unit-of-work enlistment); mixed pairs are rejected.
    /// </summary>
    Task<bool> TrySetOperatorGovernanceDispositionAsync(
        ScopeContext scope,
        Guid runId,
        string decision,
        string? rationale,
        string actorUserId,
        DateTime occurredUtc,
        CancellationToken ct,
        System.Data.IDbConnection? connection = null,
        System.Data.IDbTransaction? transaction = null);

    /// <summary>Lists non-archived runs for <paramref name="architectureId" />, newest <c>CreatedUtc</c> first.</summary>
    Task<IReadOnlyList<RunRecord>> ListByArchitectureIdAsync(
        ScopeContext scope,
        Guid architectureId,
        CancellationToken ct);

    /// <summary>Counts non-archived runs for <paramref name="architectureId" /> in scope.</summary>
    Task<int> CountByArchitectureIdAsync(
        ScopeContext scope,
        Guid architectureId,
        CancellationToken ct);

    /// <summary>
    ///     Lists non-archived runs in <paramref name="scope" /> with null <see cref="RunRecord.ArchitectureId" />,
    ///     ordered by ascending <c>CreatedUtc</c> and SQL <c>uniqueidentifier</c> order for <c>RunId</c>.
    ///     A null <paramref name="after" /> starts at the first row. Otherwise returns rows strictly after
    ///     that key, which must come from the same scope. A nonpositive <paramref name="take" /> returns
    ///     an empty page.
    /// </summary>
    Task<IReadOnlyList<RunRecord>> ListWithNullArchitectureIdAsync(
        ScopeContext scope,
        int take,
        (DateTime CreatedUtc, Guid RunId)? after,
        CancellationToken ct);
}

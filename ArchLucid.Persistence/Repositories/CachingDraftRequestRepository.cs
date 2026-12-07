using System.Diagnostics;

using ArchLucid.Contracts.Drafts;
using ArchLucid.Core.Diagnostics;
using ArchLucid.Core.Pagination;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Caching;
using ArchLucid.Persistence.Data.Repositories;

namespace ArchLucid.Persistence.Repositories;

/// <summary>
///     Decorates <see cref="IDraftRequestRepository.GetAsync" /> with hot-path read caching for architecture draft open.
/// </summary>
public sealed class CachingDraftRequestRepository(
    IDraftRequestRepository inner,
    IHotPathReadCache hotPathReadCache) : IDraftRequestRepository
{
    private readonly IDraftRequestRepository _inner = inner ?? throw new ArgumentNullException(nameof(inner));

    private readonly IHotPathReadCache _hotPathReadCache =
        hotPathReadCache ?? throw new ArgumentNullException(nameof(hotPathReadCache));

    public Task<DraftRequestAccessMetadata?> GetAccessMetadataAsync(
        Guid tenantId, Guid workspaceId, Guid projectId, Guid draftId, CancellationToken cancellationToken) =>
        _inner.GetAccessMetadataAsync(tenantId, workspaceId, projectId, draftId, cancellationToken);

    public Task<DraftRequestResponse?> GetAtAccessRevisionAsync(
        Guid tenantId, Guid workspaceId, Guid projectId, Guid draftId,
        DateTime expectedUpdatedUtc, CancellationToken cancellationToken) =>
        _inner.GetAtAccessRevisionAsync(tenantId, workspaceId, projectId, draftId, expectedUpdatedUtc, cancellationToken);

    public async Task<DraftRequestResponse?> UpdateAtAccessRevisionAsync(
        DraftRequestResponse draft, CancellationToken cancellationToken)
    {
        DraftRequestResponse? updated = await _inner.UpdateAtAccessRevisionAsync(draft, cancellationToken);
        await InvalidateDraftAsync(draft.TenantId, draft.WorkspaceId, draft.ProjectId, draft.DraftId);
        return updated;
    }

    /// <inheritdoc />
    public async Task<DraftRequestResponse?> GetAsync(
        Guid tenantId,
        Guid workspaceId,
        Guid projectId,
        Guid draftId,
        CancellationToken cancellationToken)
    {
        ScopeContext scope = new()
        {
            TenantId = tenantId,
            WorkspaceId = workspaceId,
            ProjectId = projectId,
        };

        DraftGetHangDiagnostics.Log("cache_get_draft_started", ("draftId", draftId));
        Stopwatch stopwatch = Stopwatch.StartNew();
        int factoryInvoked = 0;

        DraftRequestResponse? result = await _hotPathReadCache.GetOrCreateAsync(
            HotPathCacheKeys.DraftRequest(scope, draftId),
            async innerCt =>
            {
                Interlocked.Exchange(ref factoryInvoked, 1);
                DraftGetHangDiagnostics.Log("cache_get_draft_factory_entered", ("draftId", draftId));

                return await _inner.GetAsync(tenantId, workspaceId, projectId, draftId, innerCt);
            },
            cancellationToken);

        DraftGetHangDiagnostics.Log(
            "cache_get_draft_completed",
            ("draftId", draftId),
            ("durationMs", stopwatch.ElapsedMilliseconds),
            ("factoryInvoked", factoryInvoked == 1),
            ("found", result is not null));

        return result;
    }

    /// <inheritdoc />
    public async Task<DraftRequestResponse> CreateAsync(
        Guid tenantId,
        Guid workspaceId,
        Guid projectId,
        string createdByUserId,
        DraftRequestDocument document,
        CancellationToken cancellationToken)
    {
        DraftRequestResponse created = await _inner.CreateAsync(
            tenantId,
            workspaceId,
            projectId,
            createdByUserId,
            document,
            cancellationToken);

        await InvalidateDraftAsync(tenantId, workspaceId, projectId, created.DraftId);

        return created;
    }

    /// <inheritdoc />
    public async Task<DraftRequestResponse?> TryBindConversationThreadAsync(
        DraftRequestResponse expected, Guid threadId, CancellationToken ct)
    {
        try
        {
            return await _inner.TryBindConversationThreadAsync(expected, threadId, ct);
        }
        finally
        {
            // Even if the write succeeded and the refresh was canceled, evict the prior revision.
            await InvalidateDraftAsync(expected.TenantId, expected.WorkspaceId, expected.ProjectId, expected.DraftId);
        }
    }

    /// <inheritdoc />
    public async Task<DraftRequestResponse?> UpdateAsync(
        Guid tenantId,
        Guid workspaceId,
        Guid projectId,
        Guid draftId,
        DraftRequestStatus status,
        DraftRequestDocument document,
        string? redirectReason,
        string? spawnedRunId,
        CancellationToken cancellationToken,
        Guid? spawnedArchitectureVersionId = null,
        byte[]? spawnedDocumentContentHashSha256 = null,
        System.Data.IDbConnection? connection = null,
        System.Data.IDbTransaction? transaction = null,
        DraftRequestResponse? resultSeed = null)
    {
        DraftRequestResponse? updated = await _inner.UpdateAsync(
            tenantId,
            workspaceId,
            projectId,
            draftId,
            status,
            document,
            redirectReason,
            spawnedRunId,
            cancellationToken,
            spawnedArchitectureVersionId,
            spawnedDocumentContentHashSha256,
            connection,
            transaction,
            resultSeed);

        // Invalidate even when enlisted: draft cache is non-transactional; a miss is safer than a stale hit.
        if (updated is not null)
        {
            await InvalidateDraftAsync(tenantId, workspaceId, projectId, draftId);
        }

        return updated;
    }

    /// <inheritdoc />
    public async Task<DraftIntakeReaperBatchResult> HardDeleteTerminalDraftsBatchAsync(
        DateTimeOffset updatedBeforeUtc,
        int batchSize,
        CancellationToken cancellationToken)
    {
        DraftIntakeReaperBatchResult batch = await _inner.HardDeleteTerminalDraftsBatchAsync(
            updatedBeforeUtc, batchSize, cancellationToken);

        foreach (DraftIntakeReapedDraft draft in batch.DeletedDrafts)
        {
            await InvalidateDraftAsync(
                draft.TenantId, draft.WorkspaceId, draft.ProjectId, draft.DraftId);
        }

        return batch;
    }

    /// <inheritdoc />
    public Task<int> CountChildBranchesAsync(
        Guid tenantId,
        Guid workspaceId,
        Guid projectId,
        Guid parentDraftId,
        CancellationToken cancellationToken)
    {
        return _inner.CountChildBranchesAsync(tenantId, workspaceId, projectId, parentDraftId, cancellationToken);
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<DraftRequestResponse>> ListRunSpawnedInScopeAsync(
        Guid tenantId,
        Guid workspaceId,
        Guid projectId,
        Guid excludeDraftId,
        int maxCount,
        CancellationToken cancellationToken)
    {
        return _inner.ListRunSpawnedInScopeAsync(
            tenantId,
            workspaceId,
            projectId,
            excludeDraftId,
            maxCount,
            cancellationToken);
    }

    /// <inheritdoc />
    public Task<PagedResponse<DraftRequestResponse>> ListForCreatorInWorkspaceAsync(
        Guid tenantId,
        Guid workspaceId,
        string createdByUserId,
        IReadOnlyList<DraftRequestStatus> statuses,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        return _inner.ListForCreatorInWorkspaceAsync(
            tenantId,
            workspaceId,
            createdByUserId,
            statuses,
            page,
            pageSize,
            cancellationToken);
    }

    /// <inheritdoc />
    public Task<bool> ExistsMutableDraftWithSystemNameInWorkspaceAsync(
        Guid tenantId,
        Guid workspaceId,
        string systemName,
        Guid? excludeDraftId,
        CancellationToken cancellationToken)
    {
        return _inner.ExistsMutableDraftWithSystemNameInWorkspaceAsync(
            tenantId,
            workspaceId,
            systemName,
            excludeDraftId,
            cancellationToken);
    }

    /// <inheritdoc />
    public Task<DraftRequestResponse?> GetBySpawnedRunIdAsync(
        Guid tenantId,
        Guid workspaceId,
        Guid projectId,
        string spawnedRunId,
        CancellationToken cancellationToken)
    {
        return _inner.GetBySpawnedRunIdAsync(
            tenantId,
            workspaceId,
            projectId,
            spawnedRunId,
            cancellationToken);
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<DraftRequestResponse>> ListByArchitectureIdAsync(
        Guid tenantId,
        Guid workspaceId,
        Guid projectId,
        Guid architectureId,
        CancellationToken cancellationToken)
    {
        return _inner.ListByArchitectureIdAsync(
            tenantId,
            workspaceId,
            projectId,
            architectureId,
            cancellationToken);
    }

    /// <inheritdoc />
    public Task<int> CountByArchitectureIdAsync(
        Guid tenantId,
        Guid workspaceId,
        Guid projectId,
        Guid architectureId,
        CancellationToken cancellationToken)
    {
        return _inner.CountByArchitectureIdAsync(
            tenantId,
            workspaceId,
            projectId,
            architectureId,
            cancellationToken);
    }

    /// <inheritdoc />
    public async Task<bool> SetArchitectureIdAsync(
        Guid tenantId,
        Guid workspaceId,
        Guid projectId,
        Guid draftId,
        Guid architectureId,
        CancellationToken cancellationToken)
    {
        bool updated = await _inner.SetArchitectureIdAsync(
            tenantId,
            workspaceId,
            projectId,
            draftId,
            architectureId,
            cancellationToken);

        if (updated)
        {
            await InvalidateDraftAsync(tenantId, workspaceId, projectId, draftId);
        }

        return updated;
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<DraftRequestResponse>> ListWithNullArchitectureIdAsync(
        Guid tenantId,
        Guid workspaceId,
        Guid projectId,
        int take,
        (DateTime CreatedUtc, Guid DraftId)? after,
        CancellationToken cancellationToken)
    {
        return _inner.ListWithNullArchitectureIdAsync(
            tenantId,
            workspaceId,
            projectId,
            take,
            after,
            cancellationToken);
    }

    private Task InvalidateDraftAsync(
        Guid tenantId,
        Guid workspaceId,
        Guid projectId,
        Guid draftId)
    {
        ScopeContext scope = new()
        {
            TenantId = tenantId,
            WorkspaceId = workspaceId,
            ProjectId = projectId,
        };

        // The write has completed, so the cache entry still needs eviction if the caller disconnects.
        return HotPathCacheEviction.RemoveDraftRequestAsync(_hotPathReadCache, scope, draftId, CancellationToken.None);
    }
}

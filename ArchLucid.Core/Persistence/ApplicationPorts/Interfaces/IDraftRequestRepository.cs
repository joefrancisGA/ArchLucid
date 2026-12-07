using System.Data;

using ArchLucid.Contracts.Drafts;
using ArchLucid.Core.Pagination;

namespace ArchLucid.Persistence.Data.Repositories;

/// <summary>Reads and writes <c>dbo.DraftRequests</c> for tenant-scoped Socratic intake drafts (ADR 0048).</summary>
public interface IDraftRequestRepository
{
    Task<DraftRequestResponse?> GetAsync(
        Guid tenantId,
        Guid workspaceId,
        Guid projectId,
        Guid draftId,
        CancellationToken cancellationToken);

    Task<DraftRequestAccessMetadata?> GetAccessMetadataAsync(
        Guid tenantId, Guid workspaceId, Guid projectId, Guid draftId, CancellationToken cancellationToken);

    Task<DraftRequestResponse?> GetAtAccessRevisionAsync(
        Guid tenantId, Guid workspaceId, Guid projectId, Guid draftId,
        DateTime expectedUpdatedUtc, CancellationToken cancellationToken);

    Task<DraftRequestResponse?> UpdateAtAccessRevisionAsync(
        DraftRequestResponse draft, CancellationToken cancellationToken);

    Task<DraftRequestResponse> CreateAsync(
        Guid tenantId,
        Guid workspaceId,
        Guid projectId,
        string createdByUserId,
        DraftRequestDocument document,
        CancellationToken cancellationToken);

    /// <summary>Conditionally binds a fresh intake conversation without overwriting a changed draft revision.</summary>
    Task<DraftRequestResponse?> TryBindConversationThreadAsync(
        DraftRequestResponse expected, Guid threadId, CancellationToken ct) =>
        Task.FromResult<DraftRequestResponse?>(null);

    /// <summary>
    ///     Updates a draft row. Optional <paramref name="connection"/> / <paramref name="transaction"/> must be
    ///     both null (owned connection) or both non-null (unit-of-work enlistment); mixed pairs are rejected.
    ///     When <paramref name="resultSeed"/> is provided and the update succeeds, repositories stamp
    ///     <c>UpdatedUtc</c> / content hash onto that instance instead of opening a second connection to re-read
    ///     (required for enlisted same-TX Keep-mine writes that must not observe an uncommitted row on a new connection).
    /// </summary>
    Task<DraftRequestResponse?> UpdateAsync(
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
        IDbConnection? connection = null,
        IDbTransaction? transaction = null,
        DraftRequestResponse? resultSeed = null);

    /// <summary>
    ///     Hard-deletes up to <paramref name="batchSize" /> terminal drafts
    ///     (<see cref="DraftRequestStatus.Redirected" /> / <see cref="DraftRequestStatus.Abandoned" />)
    ///     with <c>UpdatedUtc</c> before <paramref name="updatedBeforeUtc" />.
    /// </summary>
    Task<DraftIntakeReaperBatchResult> HardDeleteTerminalDraftsBatchAsync(
        DateTimeOffset updatedBeforeUtc,
        int batchSize,
        CancellationToken cancellationToken);

    /// <summary>Counts drafts whose document <c>parentDraftId</c> matches <paramref name="parentDraftId" />.</summary>
    Task<int> CountChildBranchesAsync(
        Guid tenantId,
        Guid workspaceId,
        Guid projectId,
        Guid parentDraftId,
        CancellationToken cancellationToken);

    /// <summary>
    ///     Lists run-spawned drafts in scope (newest first) for repeat-pilot answer reuse.
    ///     Excludes <paramref name="excludeDraftId" /> when non-empty.
    /// </summary>
    Task<IReadOnlyList<DraftRequestResponse>> ListRunSpawnedInScopeAsync(
        Guid tenantId,
        Guid workspaceId,
        Guid projectId,
        Guid excludeDraftId,
        int maxCount,
        CancellationToken cancellationToken);

    /// <summary>
    ///     Returns <see langword="true" /> when the workspace has a mutable draft
    ///     (<see cref="DraftRequestStatus.Drafting" /> or <see cref="DraftRequestStatus.Admitted" />) whose document
    ///     <c>systemName</c> matches <paramref name="systemName" /> case-insensitively.
    /// </summary>
    Task<bool> ExistsMutableDraftWithSystemNameInWorkspaceAsync(
        Guid tenantId,
        Guid workspaceId,
        string systemName,
        Guid? excludeDraftId,
        CancellationToken cancellationToken);

    /// <summary>
    ///     Lists drafts for the signed-in creator across all projects in a workspace,
    ///     newest <see cref="DraftRequestResponse.UpdatedUtc" /> first.
    /// </summary>
    Task<PagedResponse<DraftRequestResponse>> ListForCreatorInWorkspaceAsync(
        Guid tenantId,
        Guid workspaceId,
        string createdByUserId,
        IReadOnlyList<DraftRequestStatus> statuses,
        int page,
        int pageSize,
        CancellationToken cancellationToken);

    /// <summary>Wave-5 suggestion 44: lookup draft that spawned a run for commit-time hash verification.</summary>
    Task<DraftRequestResponse?> GetBySpawnedRunIdAsync(
        Guid tenantId,
        Guid workspaceId,
        Guid projectId,
        string spawnedRunId,
        CancellationToken cancellationToken);

    /// <summary>Lists drafts linked to <paramref name="architectureId" /> in scope, newest <c>UpdatedUtc</c> first.</summary>
    Task<IReadOnlyList<DraftRequestResponse>> ListByArchitectureIdAsync(
        Guid tenantId,
        Guid workspaceId,
        Guid projectId,
        Guid architectureId,
        CancellationToken cancellationToken);

    /// <summary>Counts drafts linked to <paramref name="architectureId" /> in scope.</summary>
    Task<int> CountByArchitectureIdAsync(
        Guid tenantId,
        Guid workspaceId,
        Guid projectId,
        Guid architectureId,
        CancellationToken cancellationToken);

    /// <summary>Sets <c>ArchitectureId</c> on a scoped draft when the identity is first ensured.</summary>
    Task<bool> SetArchitectureIdAsync(
        Guid tenantId,
        Guid workspaceId,
        Guid projectId,
        Guid draftId,
        Guid architectureId,
        CancellationToken cancellationToken);

    /// <summary>
    ///     Lists drafts in scope with null <see cref="DraftRequestResponse.ArchitectureId" />,
    ///     ordered by ascending <c>CreatedUtc</c> and SQL <c>uniqueidentifier</c> order for <c>DraftId</c>.
    ///     A null <paramref name="after" /> starts at the first row. Otherwise returns rows strictly after
    ///     that key, which must come from the same scope. A nonpositive <paramref name="take" /> returns
    ///     an empty page.
    /// </summary>
    Task<IReadOnlyList<DraftRequestResponse>> ListWithNullArchitectureIdAsync(
        Guid tenantId,
        Guid workspaceId,
        Guid projectId,
        int take,
        (DateTime CreatedUtc, Guid DraftId)? after,
        CancellationToken cancellationToken);
}

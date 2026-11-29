using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;
using ArchLucid.Persistence.Connections;
using ArchLucid.Persistence.Serialization;

using Dapper;

namespace ArchLucid.Persistence.Orchestration.AnalysisRecovery;

/// <summary>Scoped draft storage separate from the one authoritative findings snapshot per graph.</summary>
public sealed class SqlAuthorityFindingsReviewDraftRepository(
    ISqlConnectionFactory connections, IScopeContextProvider scopes) : IAuthorityFindingsReviewDraftRepository
{
    public async Task InsertAsync(ProjectScopeKey scope, FindingsSnapshot draft, IArchLucidUnitOfWork unitOfWork, CancellationToken ct)
    {
        RequireScope(scope);
        if (!unitOfWork.SupportsExternalTransaction)
            throw new InvalidOperationException("Draft findings must be checkpointed in the scoped SQL transaction.");

        const string sql = """
            INSERT dbo.AuthorityFindingsReviewDrafts (TenantId, WorkspaceId, ProjectId, RunId, DraftId, DraftJson)
            SELECT @TenantId, @WorkspaceId, @ProjectId, r.RunId, @DraftId, @DraftJson
            FROM dbo.Runs r
            WHERE r.TenantId = @TenantId AND r.WorkspaceId = @WorkspaceId AND r.ScopeProjectId = @ProjectId
                AND r.RunId = @RunId AND r.GoldenManifestId IS NULL AND r.FindingsSnapshotId IS NULL AND r.ArchivedUtc IS NULL;
            """;
        int saved = await unitOfWork.Connection.ExecuteAsync(new CommandDefinition(sql, new
        {
            scope.TenantId, scope.WorkspaceId, scope.ProjectId, draft.RunId,
            DraftId = draft.FindingsSnapshotId, DraftJson = JsonEntitySerializer.Serialize(draft),
        }, unitOfWork.Transaction, cancellationToken: ct));

        if (saved != 1)
            throw new InvalidOperationException("The review draft must belong to an unsealed run without authoritative findings.");
    }

    public async Task<FindingsSnapshot?> ReadAsync(ProjectScopeKey scope, Guid runId, Guid draftId, CancellationToken ct)
    {
        RequireScope(scope);
        const string sql = """
            SELECT DraftJson FROM dbo.AuthorityFindingsReviewDrafts
            WHERE TenantId = @TenantId AND WorkspaceId = @WorkspaceId AND ProjectId = @ProjectId
                AND RunId = @RunId AND DraftId = @DraftId;
            """;

        await using var db = await connections.CreateOpenConnectionAsync(ct);
        string? json = await db.QuerySingleOrDefaultAsync<string>(new CommandDefinition(sql, new
        {
            scope.TenantId, scope.WorkspaceId, scope.ProjectId, RunId = runId, DraftId = draftId,
        }, cancellationToken: ct));

        return json is null ? null : JsonEntitySerializer.Deserialize<FindingsSnapshot>(json);
    }

    private void RequireScope(ProjectScopeKey key)
    {
        ScopeContext active = scopes.GetCurrentScope();
        if (!key.Matches(active.TenantId, active.WorkspaceId, active.ProjectId))
            throw new UnauthorizedAccessException("The runtime scope does not authorize this Authority review draft.");
    }
}

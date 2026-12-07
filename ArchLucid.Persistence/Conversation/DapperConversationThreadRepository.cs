using System.Data;
using System.Diagnostics.CodeAnalysis;

using ArchLucid.Core.Conversation;
using ArchLucid.Core.Pagination;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Tenancy;
using ArchLucid.Persistence.Connections;
using ArchLucid.Persistence.Data.Infrastructure;
using ArchLucid.Persistence.Transactions;

using Dapper;

using Microsoft.Data.SqlClient;

namespace ArchLucid.Persistence.Conversation;

/// <summary>
///     SQL Server <see cref="IConversationThreadRepository" /> for <c>dbo.ConversationThreads</c>.
/// </summary>
[ExcludeFromCodeCoverage(Justification = "SQL-dependent repository; requires live SQL Server for integration testing.")]
public sealed class DapperConversationThreadRepository(
    ISqlConnectionFactory connectionFactory,
    IScopeContextProvider scopeContextProvider)
    : IConversationThreadRepository
{
    /// <inheritdoc />
    public async Task CreateAsync(ConversationThread thread, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(thread);
        const string sql = """
                           INSERT INTO dbo.ConversationThreads
                           (
                               ThreadId, TenantId, WorkspaceId, ProjectId,
                               RunId, BaseRunId, TargetRunId,
                               Title, CreatedUtc, LastUpdatedUtc
                           )
                           VALUES
                           (
                               @ThreadId, @TenantId, @WorkspaceId, @ProjectId,
                               @RunId, @BaseRunId, @TargetRunId,
                               @Title, @CreatedUtc, @LastUpdatedUtc
                           );
                           """;

        await using SqlConnection connection = await connectionFactory.CreateOpenConnectionAsync(ct);
        await connection.ExecuteAsync(new CommandDefinition(sql, thread, cancellationToken: ct));
    }

    /// <inheritdoc />
    [TenantScopeExempt(
        TenantScopeExemptReason.Operational,
        "Conversation thread lookup by ThreadId within the active tenant catalog.")]
    public async Task<ConversationThread?> GetByIdAsync(Guid threadId, CancellationToken ct)
    {
        ScopeContext scope = scopeContextProvider.GetCurrentScope();
        string sql = $"""
                           SELECT ThreadId, TenantId, WorkspaceId, ProjectId,
                                  RunId, BaseRunId, TargetRunId,
                                  Title, CreatedUtc, LastUpdatedUtc, ArchivedUtc
                           FROM dbo.ConversationThreads
                           WHERE ThreadId = @ThreadId
                             AND ArchivedUtc IS NULL
                           {PersistenceTenantScope.AndTripleWhere(scope)};
                           """;

        await using SqlConnection connection = await connectionFactory.CreateOpenConnectionAsync(ct);
        return await connection.QueryFirstOrDefaultAsync<ConversationThread>(
            new CommandDefinition(sql, new
            {
                ThreadId = threadId,
                ScopeTenantId = scope.TenantId,
                ScopeWorkspaceId = scope.WorkspaceId,
                ScopeProjectId = scope.ProjectId
            }, cancellationToken: ct));
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ConversationThread>> ListByScopeAsync(
        Guid tenantId,
        Guid workspaceId,
        Guid projectId,
        int take,
        CancellationToken ct)
    {
        take = Math.Clamp(take, 1, 200);
        const string sql = """
                           SELECT TOP (@Take)
                               ThreadId, TenantId, WorkspaceId, ProjectId,
                               RunId, BaseRunId, TargetRunId,
                               Title, CreatedUtc, LastUpdatedUtc, ArchivedUtc
                           FROM dbo.ConversationThreads
                           WHERE TenantId = @TenantId
                             AND WorkspaceId = @WorkspaceId
                             AND ProjectId = @ProjectId
                             AND ArchivedUtc IS NULL
                           ORDER BY LastUpdatedUtc DESC, ThreadId ASC;
                           """;

        await using SqlConnection connection = await connectionFactory.CreateOpenConnectionAsync(ct);
        IEnumerable<ConversationThread> rows = await connection.QueryAsync<ConversationThread>(
            new CommandDefinition(
                sql,
                new { TenantId = tenantId, WorkspaceId = workspaceId, ProjectId = projectId, Take = take },
                cancellationToken: ct));
        return rows.ToList();
    }

    /// <inheritdoc />
    public async Task<(IReadOnlyList<ConversationThread> Items, int TotalCount)> ListByScopePagedAsync(
        Guid tenantId,
        Guid workspaceId,
        Guid projectId,
        int skip,
        int take,
        CancellationToken ct)
    {
        take = Math.Clamp(take, 1, PaginationDefaults.MaxPageSize);
        skip = Math.Max(skip, 0);

        const string pageSql = """
                               SELECT
                                   ThreadId, TenantId, WorkspaceId, ProjectId,
                                   RunId, BaseRunId, TargetRunId,
                                   Title, CreatedUtc, LastUpdatedUtc, ArchivedUtc
                               FROM dbo.ConversationThreads
                               WHERE TenantId = @TenantId
                                 AND WorkspaceId = @WorkspaceId
                                 AND ProjectId = @ProjectId
                                 AND ArchivedUtc IS NULL
                               ORDER BY LastUpdatedUtc DESC, ThreadId ASC
                               OFFSET @Skip ROWS FETCH NEXT @Take ROWS ONLY;
                               """;

        const string batchSql = """
                                SELECT COUNT(*)
                                FROM dbo.ConversationThreads
                                WHERE TenantId = @TenantId
                                  AND WorkspaceId = @WorkspaceId
                                  AND ProjectId = @ProjectId
                                  AND ArchivedUtc IS NULL;

                                """
                                + pageSql;

        object parameters = new
        {
            TenantId = tenantId,
            WorkspaceId = workspaceId,
            ProjectId = projectId,
            Skip = skip,
            Take = take
        };

        await using SqlConnection connection = await connectionFactory.CreateOpenConnectionAsync(ct);

        await using SqlMapper.GridReader multi = await connection.QueryMultipleAsync(
            new CommandDefinition(batchSql, parameters, cancellationToken: ct));

        int total = await multi.ReadSingleAsync<int>();
        IEnumerable<ConversationThread> rows = await multi.ReadAsync<ConversationThread>();

        return (rows.ToList(), total);
    }

    /// <inheritdoc />
    [TenantScopeExempt(
        TenantScopeExemptReason.Operational,
        "Conversation thread touch by ThreadId within the active tenant catalog.")]
    public async Task UpdateLastUpdatedAsync(
        Guid threadId,
        DateTime updatedUtc,
        CancellationToken ct,
        IDbConnection? connection = null,
        IDbTransaction? transaction = null)
    {
        EnlistedConnectionTransactionPair.RequireBothOrNeither(connection, transaction);
        ScopeContext scope = scopeContextProvider.GetCurrentScope();
        string sql = $"""
                           UPDATE dbo.ConversationThreads
                           SET LastUpdatedUtc = @UpdatedUtc
                           WHERE ThreadId = @ThreadId
                             AND ArchivedUtc IS NULL
                             AND LastUpdatedUtc < @UpdatedUtc
                           {PersistenceTenantScope.AndTripleWhere(scope)};
                           """;

        object args = new
        {
            ThreadId = threadId,
            UpdatedUtc = updatedUtc,
            ScopeTenantId = scope.TenantId,
            ScopeWorkspaceId = scope.WorkspaceId,
            ScopeProjectId = scope.ProjectId
        };

        if (connection is not null)
        {
            await connection.ExecuteAsync(new CommandDefinition(sql, args, transaction, cancellationToken: ct));

            return;
        }

        await using SqlConnection owned = await connectionFactory.CreateOpenConnectionAsync(ct);
        await owned.ExecuteAsync(new CommandDefinition(sql, args, cancellationToken: ct));
    }

    /// <inheritdoc />
    [TenantScopeExempt(
        TenantScopeExemptReason.Operational,
        "Cross-tenant retention job archives stale threads by LastUpdatedUtc cutoff.")]
    public async Task<int> ArchiveThreadsLastUpdatedBeforeAsync(DateTimeOffset cutoffUtc, CancellationToken ct)
    {
        const string sql = """
                           UPDATE dbo.ConversationThreads
                           SET ArchivedUtc = SYSUTCDATETIME()
                           WHERE ArchivedUtc IS NULL AND LastUpdatedUtc < @Cutoff;
                           """;

        await using SqlConnection connection = await connectionFactory.CreateOpenConnectionAsync(ct);
        return await connection.ExecuteAsync(
            new CommandDefinition(sql, new { Cutoff = cutoffUtc.UtcDateTime }, cancellationToken: ct));
    }
}

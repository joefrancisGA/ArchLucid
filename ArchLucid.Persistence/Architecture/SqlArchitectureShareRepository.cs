using System.Data;

using ArchLucid.Core.Persistence.ApplicationPorts.Architecture;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Connections;
using ArchLucid.Persistence.Transactions;

using Dapper;

using Microsoft.Data.SqlClient;

namespace ArchLucid.Persistence.Architecture;

public sealed class SqlArchitectureShareRepository(ISqlConnectionFactory connectionFactory)
    : IArchitectureShareRepository
{
    public async Task<IReadOnlyList<ArchitectureShareRecord>> ListByArchitectureIdAsync(
        ScopeContext scope,
        Guid architectureId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);

        const string sql = """
            SELECT
                s.ArchitectureId,
                s.ActorOid,
                s.Role,
                s.GrantedBy,
                s.GrantedUtc,
                s.RowVersion
            FROM dbo.ArchitectureShares s
            INNER JOIN dbo.Architectures a ON a.ArchitectureId = s.ArchitectureId
            WHERE a.TenantId = @TenantId
              AND a.WorkspaceId = @WorkspaceId
              AND a.ScopeProjectId = @ScopeProjectId
              AND s.ArchitectureId = @ArchitectureId
            ORDER BY s.ActorOid;
            """;

        using System.Data.IDbConnection connection = await connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        IEnumerable<ArchitectureShareRecord> rows = await connection.QueryAsync<ArchitectureShareRecord>(
            new CommandDefinition(
                sql,
                new
                {
                    scope.TenantId,
                    scope.WorkspaceId,
                    ScopeProjectId = scope.ProjectId,
                    ArchitectureId = architectureId,
                },
                cancellationToken: cancellationToken));

        return rows.ToList();
    }

    public async Task<ArchitectureShareRecord?> TryGetAsync(
        ScopeContext scope,
        Guid architectureId,
        string actorOid,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentException.ThrowIfNullOrWhiteSpace(actorOid);

        const string sql = """
            SELECT
                s.ArchitectureId,
                s.ActorOid,
                s.Role,
                s.GrantedBy,
                s.GrantedUtc,
                s.RowVersion
            FROM dbo.ArchitectureShares s
            INNER JOIN dbo.Architectures a ON a.ArchitectureId = s.ArchitectureId
            WHERE a.TenantId = @TenantId
              AND a.WorkspaceId = @WorkspaceId
              AND a.ScopeProjectId = @ScopeProjectId
              AND s.ArchitectureId = @ArchitectureId
              AND s.ActorOid = @ActorOid;
            """;

        using System.Data.IDbConnection connection = await connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        return await connection.QuerySingleOrDefaultAsync<ArchitectureShareRecord>(
            new CommandDefinition(
                sql,
                new
                {
                    scope.TenantId,
                    scope.WorkspaceId,
                    ScopeProjectId = scope.ProjectId,
                    ArchitectureId = architectureId,
                    ActorOid = actorOid.Trim(),
                },
                cancellationToken: cancellationToken));
    }

    public async Task UpsertAsync(
        ScopeContext scope,
        ArchitectureShareRecord record,
        CancellationToken cancellationToken = default,
        IDbConnection? connection = null,
        IDbTransaction? transaction = null)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(record);
        EnlistedConnectionTransactionPair.RequireBothOrNeither(connection, transaction);

        const string sql = """
            MERGE dbo.ArchitectureShares AS target
            USING (
                SELECT
                    @ArchitectureId AS ArchitectureId,
                    @ActorOid AS ActorOid,
                    @TenantId AS TenantId,
                    @WorkspaceId AS WorkspaceId,
                    @ScopeProjectId AS ScopeProjectId) AS source
            ON target.ArchitectureId = source.ArchitectureId
               AND target.ActorOid = source.ActorOid
               AND target.TenantId = source.TenantId
               AND target.WorkspaceId = source.WorkspaceId
               AND target.ScopeProjectId = source.ScopeProjectId
            WHEN MATCHED THEN
                UPDATE SET
                    Role = @Role,
                    GrantedBy = @GrantedBy,
                    GrantedUtc = @GrantedUtc
            WHEN NOT MATCHED THEN
                INSERT (
                    ArchitectureId,
                    ActorOid,
                    TenantId,
                    WorkspaceId,
                    ScopeProjectId,
                    Role,
                    GrantedBy,
                    GrantedUtc)
                VALUES (
                    @ArchitectureId,
                    @ActorOid,
                    @TenantId,
                    @WorkspaceId,
                    @ScopeProjectId,
                    @Role,
                    @GrantedBy,
                    @GrantedUtc);
            """;

        object args = new
        {
            record.ArchitectureId,
            ActorOid = record.ActorOid.Trim(),
            scope.TenantId,
            scope.WorkspaceId,
            ScopeProjectId = scope.ProjectId,
            record.Role,
            record.GrantedBy,
            record.GrantedUtc,
        };

        if (connection is not null)
        {
            await connection.ExecuteAsync(
                new CommandDefinition(sql, args, transaction, cancellationToken: cancellationToken));
            return;
        }

        await using SqlConnection owned = await connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        await owned.ExecuteAsync(new CommandDefinition(sql, args, cancellationToken: cancellationToken));
    }

    public async Task<bool> TryDeleteAsync(
        ScopeContext scope,
        Guid architectureId,
        string actorOid,
        CancellationToken cancellationToken = default,
        IDbConnection? connection = null,
        IDbTransaction? transaction = null)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentException.ThrowIfNullOrWhiteSpace(actorOid);
        EnlistedConnectionTransactionPair.RequireBothOrNeither(connection, transaction);

        const string sql = """
            DELETE s
            FROM dbo.ArchitectureShares s
            INNER JOIN dbo.Architectures a ON a.ArchitectureId = s.ArchitectureId
            WHERE a.TenantId = @TenantId
              AND a.WorkspaceId = @WorkspaceId
              AND a.ScopeProjectId = @ScopeProjectId
              AND s.ArchitectureId = @ArchitectureId
              AND s.ActorOid = @ActorOid;
            """;

        object args = new
        {
            scope.TenantId,
            scope.WorkspaceId,
            ScopeProjectId = scope.ProjectId,
            ArchitectureId = architectureId,
            ActorOid = actorOid.Trim(),
        };

        if (connection is not null)
        {
            int enlistedRows = await connection.ExecuteAsync(
                new CommandDefinition(sql, args, transaction, cancellationToken: cancellationToken));
            return enlistedRows > 0;
        }

        await using SqlConnection owned = await connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        int rows = await owned.ExecuteAsync(new CommandDefinition(sql, args, cancellationToken: cancellationToken));
        return rows > 0;
    }

    public async Task<int> CountByArchitectureIdAsync(
        ScopeContext scope,
        Guid architectureId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);

        const string sql = """
            SELECT COUNT(1)
            FROM dbo.ArchitectureShares s
            INNER JOIN dbo.Architectures a ON a.ArchitectureId = s.ArchitectureId
            WHERE a.TenantId = @TenantId
              AND a.WorkspaceId = @WorkspaceId
              AND a.ScopeProjectId = @ScopeProjectId
              AND s.ArchitectureId = @ArchitectureId;
            """;

        using System.Data.IDbConnection connection = await connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        return await connection.ExecuteScalarAsync<int>(
            new CommandDefinition(
                sql,
                new
                {
                    scope.TenantId,
                    scope.WorkspaceId,
                    ScopeProjectId = scope.ProjectId,
                    ArchitectureId = architectureId,
                },
                cancellationToken: cancellationToken));
    }
}

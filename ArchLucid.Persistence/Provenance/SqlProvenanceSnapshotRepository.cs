using System.Data;
using System.Data.Common;
using System.Diagnostics.CodeAnalysis;

using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Connections;
using ArchLucid.Contracts.Persistence.Data;

using Dapper;

using Microsoft.Data.SqlClient;

namespace ArchLucid.Persistence.Provenance;

/// <summary>
///     SQL Server-backed implementation of <see cref="IProvenanceSnapshotRepository" />.
///     Persists and retrieves <see cref="DecisionProvenanceSnapshot" /> records from the
///     <c>dbo.ProvenanceSnapshots</c> table.
/// </summary>
[ExcludeFromCodeCoverage(Justification = "SQL-dependent repository; requires live SQL Server for integration testing.")]
public sealed class SqlProvenanceSnapshotRepository(ISqlConnectionFactory connectionFactory)
    : IProvenanceSnapshotRepository
{
    private const string ReplaceSnapshotSql = """
                       DELETE FROM dbo.ProvenanceSnapshots
                       WHERE TenantId = @TenantId
                         AND WorkspaceId = @WorkspaceId
                         AND ProjectId = @ProjectId
                         AND RunId = @RunId;

                       INSERT INTO dbo.ProvenanceSnapshots (
                           Id, TenantId, WorkspaceId, ProjectId, RunId, GraphJson, CreatedUtc, SourceRevisionHash
                       )
                       VALUES (
                           @Id, @TenantId, @WorkspaceId, @ProjectId, @RunId, @GraphJson, @CreatedUtc, @SourceRevisionHash
                       );
                       """;

    public async Task SaveAsync(
        DecisionProvenanceSnapshot snapshot,
        CancellationToken ct,
        IDbConnection? connection = null,
        IDbTransaction? transaction = null)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        if (connection is not null)
        {
            if (transaction is not null)
                await ExecuteReplacementAsync(connection, transaction, snapshot, ct);
            else
                await ReplaceInLocalTransactionAsync(connection, snapshot, ct);

            return;
        }

        await using SqlConnection owned = await connectionFactory.CreateOpenConnectionAsync(ct);
        await ReplaceInLocalTransactionAsync(owned, snapshot, ct);
    }

    private static async Task ReplaceInLocalTransactionAsync(
        IDbConnection connection,
        DecisionProvenanceSnapshot snapshot,
        CancellationToken ct)
    {
        // Keep the delete and insert atomic and protect the run's key range even if no row exists yet.
        if (connection is DbConnection dbConnection)
        {
            await using DbTransaction transaction =
                await dbConnection.BeginTransactionAsync(IsolationLevel.Serializable, ct);
            await ExecuteReplacementAsync(connection, transaction, snapshot, ct);
            await transaction.CommitAsync(ct);
            return;
        }

        ct.ThrowIfCancellationRequested();
        using IDbTransaction fallbackTransaction = connection.BeginTransaction(IsolationLevel.Serializable);
        await ExecuteReplacementAsync(connection, fallbackTransaction, snapshot, ct);
        ct.ThrowIfCancellationRequested();
        fallbackTransaction.Commit();
    }

    private static Task ExecuteReplacementAsync(
        IDbConnection connection,
        IDbTransaction transaction,
        DecisionProvenanceSnapshot snapshot,
        CancellationToken ct) =>
        connection.ExecuteAsync(new CommandDefinition(ReplaceSnapshotSql, snapshot, transaction, cancellationToken: ct));

    public async Task<DecisionProvenanceSnapshot?> GetByRunIdAsync(ScopeContext scope, Guid runId, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(scope);

        const string sql = """
                           SELECT TOP 1
                               Id, TenantId, WorkspaceId, ProjectId, RunId, GraphJson, CreatedUtc, SourceRevisionHash
                           FROM dbo.ProvenanceSnapshots
                           WHERE TenantId = @TenantId
                             AND WorkspaceId = @WorkspaceId
                             AND ProjectId = @ScopeProjectId
                             AND RunId = @RunId
                           ORDER BY CreatedUtc DESC;
                           """;

        await using SqlConnection connection = await connectionFactory.CreateOpenConnectionAsync(ct);
        return await connection.QuerySingleOrDefaultAsync<DecisionProvenanceSnapshot>(
            new CommandDefinition(
                sql,
                new { scope.TenantId, scope.WorkspaceId, ScopeProjectId = scope.ProjectId, RunId = runId },
                cancellationToken: ct));
    }
}

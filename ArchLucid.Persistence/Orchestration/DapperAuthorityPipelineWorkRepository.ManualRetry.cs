using System.Data;

using ArchLucid.Contracts.Common;
using ArchLucid.Core.Scoping;

using Dapper;

using Microsoft.Data.SqlClient;

namespace ArchLucid.Persistence.Orchestration;

public sealed partial class DapperAuthorityPipelineWorkRepository
{
    private const string RunScope = """
        r.RunId = @RunId AND r.TenantId = @TenantId AND r.WorkspaceId = @WorkspaceId
        AND r.ScopeProjectId = @ProjectId AND r.ArchivedUtc IS NULL
        """;

    private const string SameRunAndGeneration = """
        o.RunId = r.RunId AND o.TenantId = r.TenantId AND o.WorkspaceId = r.WorkspaceId
        AND o.ProjectId = r.ScopeProjectId AND o.ManualRetryGeneration = r.RetryCount
        """;

    private const string PendingDelivery = "o.ProcessedUtc IS NULL AND o.DeadLetteredUtc IS NULL";

    private const string SameManualLease = """
        o.OutboxId = @OutboxId AND o.ManualRetryGeneration = @Generation AND o.LockedUntilUtc = @Lease
        """;

    /// <inheritdoc />
    public async Task<bool> HasBoundManualRetryOperationAsync(ProjectScopeKey scope, Guid runId, int generation, CancellationToken ct)
    {
        string sql = $"""
            SELECT CONVERT(bit, CASE WHEN EXISTS (
                SELECT 1 FROM dbo.Runs AS r
                JOIN dbo.AuthorityPipelineWorkOutbox AS o ON {SameRunAndGeneration}
                WHERE {RunScope} AND r.RetryCount = @Generation
                  AND (r.LegacyRunStatus <> @Retrying OR o.ProcessedUtc IS NULL)
            ) THEN 1 ELSE 0 END);
            """;
        await using SqlConnection connection = await connectionFactory.CreateOpenConnectionAsync(ct);
        return await connection.ExecuteScalarAsync<bool>(new CommandDefinition(sql,
            RetryKey(scope, runId, generation), cancellationToken: ct));
    }

    /// <inheritdoc />
    public async Task<bool> CanContinueManualRetryAsync(ProjectScopeKey scope, AuthorityPipelineWorkOutboxEntry entry,
        IDbConnection? connection, IDbTransaction? transaction, CancellationToken ct, Guid? pendingManifest = null)
    {
        if (!scope.Matches(entry.TenantId, entry.WorkspaceId, entry.ProjectId) ||
            entry.ManualRetryGeneration is null || entry.LockedUntilUtc is null)
            return false;

        // Publication holds the same run-row lock that cancellation must take to change the lifecycle.
        string runLock = transaction is null ? string.Empty : "WITH (UPDLOCK, HOLDLOCK)";
        string sql = $"""
            SELECT CONVERT(bit, CASE WHEN EXISTS (
                SELECT 1 FROM dbo.Runs AS r {runLock}
                WHERE {RunScope} AND r.LegacyRunStatus = @Retrying AND r.RetryCount = @Generation
                  AND (r.GoldenManifestId IS NULL OR r.GoldenManifestId = @PendingManifest) AND EXISTS (
                      SELECT 1 FROM dbo.AuthorityPipelineWorkOutbox AS o
                      WHERE {SameRunAndGeneration} AND {SameManualLease} AND {PendingDelivery})
            ) THEN 1 ELSE 0 END);
            """;
        DynamicParameters parameters = RetryLease(scope, entry);
        parameters.Add("PendingManifest", transaction is null ? null : pendingManifest, DbType.Guid);
        CommandDefinition command = new(sql, parameters, transaction, cancellationToken: ct);

        if (connection is not null)
            return await connection.ExecuteScalarAsync<bool>(command);

        await using SqlConnection owned = await connectionFactory.CreateOpenConnectionAsync(ct);
        return await owned.ExecuteScalarAsync<bool>(command);
    }

    /// <inheritdoc />
    public async Task<AuthorityManualRetryCancellation> TryCancelManualRetryAsync(ProjectScopeKey scope, Guid runId,
        string failureReason, DateTime completedUtc, CancellationToken ct)
    {
        string sql = $"""
            SELECT r.RetryCount FROM dbo.Runs AS r WITH (UPDLOCK, HOLDLOCK)
            WHERE {RunScope} AND EXISTS (
                SELECT 1 FROM dbo.AuthorityPipelineWorkOutbox AS o WHERE {SameRunAndGeneration}
                  AND (r.LegacyRunStatus <> @Retrying OR o.ProcessedUtc IS NULL));
            """;
        await using SqlConnection connection = await connectionFactory.CreateOpenConnectionAsync(ct);
        await using SqlTransaction transaction = (SqlTransaction)await connection.BeginTransactionAsync(ct);
        int? generation = await connection.QuerySingleOrDefaultAsync<int?>(new CommandDefinition(sql,
            RetryKey(scope, runId, null), transaction, cancellationToken: ct));
        if (generation is null)
            return AuthorityManualRetryCancellation.NotOwned;

        string cancel = $"""
            UPDATE r SET LegacyRunStatus = @Failed, LastFailureReason = @FailureReason, CompletedUtc = @CompletedUtc
            FROM dbo.Runs AS r
            WHERE {RunScope} AND r.RetryCount = @Generation AND r.LegacyRunStatus = @Retrying
              AND r.GoldenManifestId IS NULL AND EXISTS (
                SELECT 1 FROM dbo.AuthorityPipelineWorkOutbox AS o WHERE {SameRunAndGeneration} AND {PendingDelivery});
            SELECT @@ROWCOUNT;
            """;
        DynamicParameters parameters = new(RetryKey(scope, runId, generation));
        parameters.Add("Failed", nameof(ArchitectureRunStatus.Failed));
        parameters.Add("FailureReason", failureReason);
        parameters.Add("CompletedUtc", completedUtc, DbType.DateTime2);
        int changed = await connection.ExecuteScalarAsync<int>(new CommandDefinition(cancel, parameters, transaction, cancellationToken: ct));
        if (changed != 1)
            return AuthorityManualRetryCancellation.AlreadyTerminal;

        // Run lock first, then outbox, just like publication and terminal failure. No canceled item is left to reclaim.
        string consume = $"""
            UPDATE o SET ProcessedUtc = SYSUTCDATETIME(), LockedUntilUtc = NULL, NextAttemptUtc = NULL
            FROM dbo.AuthorityPipelineWorkOutbox AS o
            JOIN dbo.Runs AS r ON {SameRunAndGeneration}
            WHERE {RunScope} AND r.RetryCount = @Generation AND {PendingDelivery};
            SELECT @@ROWCOUNT;
            """;
        if (await connection.ExecuteScalarAsync<int>(new CommandDefinition(consume, parameters, transaction, cancellationToken: ct)) != 1)
            throw new InvalidOperationException("The scoped Authority cancellation lost its delivery.");

        await transaction.CommitAsync(ct);
        return AuthorityManualRetryCancellation.Canceled;
    }

    /// <inheritdoc />
    public async Task<bool> FinishManualRetryDeliveryAsync(AuthorityPipelineWorkOutboxEntry entry, DateTime? nextAttemptUtc,
        string? error, CancellationToken ct, string? terminalRunFailure = null)
    {
        bool deadLetter = error is not null && nextAttemptUtc is null;
        if (deadLetter && string.IsNullOrWhiteSpace(terminalRunFailure))
            throw new ArgumentException("A dead-lettered manual delivery needs an atomic terminal run outcome.", nameof(terminalRunFailure));

        if (entry.ManualRetryGeneration is null || entry.LockedUntilUtc is null)
            return false;

        ProjectScopeKey scope = ProjectScopeKey.Create(entry.TenantId, entry.WorkspaceId, entry.ProjectId);
        string sql = $"""
            UPDATE o SET LockedUntilUtc = NULL, NextAttemptUtc = @NextAttemptUtc,
                         ProcessedUtc = CASE WHEN @Error IS NULL THEN SYSUTCDATETIME() ELSE NULL END,
                         DeadLetteredUtc = CASE WHEN @Error IS NOT NULL AND @NextAttemptUtc IS NULL
                                               THEN SYSUTCDATETIME() ELSE NULL END,
                         AttemptCount = AttemptCount + CASE WHEN @Error IS NULL THEN 0 ELSE 1 END,
                         LastAttemptError = @Error
            FROM dbo.AuthorityPipelineWorkOutbox AS o
            WHERE o.RunId = @RunId AND o.TenantId = @TenantId AND o.WorkspaceId = @WorkspaceId
              AND o.ProjectId = @ProjectId AND {SameManualLease} AND {PendingDelivery}
              AND (@Error IS NULL OR EXISTS (
                  SELECT 1 FROM dbo.Runs AS r WHERE {SameRunAndGeneration}
                    AND r.ArchivedUtc IS NULL AND r.LegacyRunStatus = @Retrying AND r.GoldenManifestId IS NULL));
            SELECT @@ROWCOUNT;
            """;
        DynamicParameters parameters = RetryLease(scope, entry);
        parameters.Add("NextAttemptUtc", nextAttemptUtc, DbType.DateTime2);
        parameters.Add("Error", error is null ? null : AuthorityPipelineWorkErrorSummary.TruncateNullable(error));
        await using SqlConnection connection = await connectionFactory.CreateOpenConnectionAsync(ct);
        if (!deadLetter)
            return await connection.ExecuteScalarAsync<int>(new CommandDefinition(sql, parameters, cancellationToken: ct)) == 1;

        await using SqlTransaction transaction = (SqlTransaction)await connection.BeginTransactionAsync(ct);
        // Same lock order as cancellation and seal publication. A worker crash must not strand the
        // same generation as Retrying once its delivery has become a dead letter.
        if (!await CanContinueManualRetryAsync(scope, entry, connection, transaction, ct) ||
            await connection.ExecuteScalarAsync<int>(new CommandDefinition(sql, parameters, transaction, cancellationToken: ct)) != 1)
            return false;

        string markFailed = $"""
            UPDATE r SET LegacyRunStatus = @Failed, CompletedUtc = SYSUTCDATETIME(), LastFailureReason = @FailureReason
            FROM dbo.Runs AS r WHERE {RunScope} AND r.RetryCount = @Generation AND r.LegacyRunStatus = @Retrying;
            SELECT @@ROWCOUNT;
            """;
        parameters.Add("Failed", nameof(ArchitectureRunStatus.Failed));
        parameters.Add("FailureReason", terminalRunFailure);
        if (await connection.ExecuteScalarAsync<int>(new CommandDefinition(markFailed, parameters, transaction, cancellationToken: ct)) != 1)
            return false;

        await transaction.CommitAsync(ct);
        return true;
    }

    private static object RetryKey(ProjectScopeKey scope, Guid runId, int? generation) => new
    {
        scope.TenantId, scope.WorkspaceId, scope.ProjectId, RunId = runId,
        Generation = generation, Retrying = nameof(ArchitectureRunStatus.Retrying),
    };

    private static DynamicParameters RetryLease(ProjectScopeKey scope, AuthorityPipelineWorkOutboxEntry entry)
    {
        DynamicParameters parameters = new(RetryKey(scope, entry.RunId, entry.ManualRetryGeneration));
        parameters.Add("OutboxId", entry.OutboxId);
        parameters.Add("Lease", entry.LockedUntilUtc, DbType.DateTime2);
        return parameters;
    }
}

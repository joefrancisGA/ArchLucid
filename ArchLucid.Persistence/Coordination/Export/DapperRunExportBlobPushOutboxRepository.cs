using System.Data;
using System.Diagnostics.CodeAnalysis;
using ArchLucid.Core.Tenancy;

using ArchLucid.Persistence.Coordination;
using ArchLucid.Persistence.Connections;
using ArchLucid.Persistence.Orchestration;

using Dapper;

using Microsoft.Data.SqlClient;

namespace ArchLucid.Persistence.Coordination.Export;

/// <summary>
///     Dapper implementation of <see cref="IRunExportBlobPushOutboxRepository" /> over
///     <c>dbo.RunExportBlobPushOutbox</c>.
/// </summary>
[ExcludeFromCodeCoverage(Justification = "SQL-dependent repository; requires live SQL Server for integration testing.")]
[TenantScopeExempt(TenantScopeExemptReason.Operational, "Outbox worker dequeues by outbox id within tenant catalog; enqueue carries scope triple on row.")]
public sealed class DapperRunExportBlobPushOutboxRepository(ISqlConnectionFactory connectionFactory)
    : IRunExportBlobPushOutboxRepository
{
    /// <inheritdoc />
    public async Task EnqueueAsync(
        Guid runId,
        Guid tenantId,
        Guid workspaceId,
        Guid projectId,
        string destinationSasUrl,
        string requestedByActorKey,
        Guid requestedByDirectoryUserId,
        bool includeFnd147SecondOrderOfflineExport = false,
        bool includeFnd149PortfolioCompareOfflineExport = false,
        string? fnd147ReleaseSha = null,
        string? fnd147Product = null,
        CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(destinationSasUrl);
        ArgumentException.ThrowIfNullOrWhiteSpace(requestedByActorKey);
        if (requestedByDirectoryUserId == Guid.Empty)
            throw new ArgumentException("Directory user ID is required.", nameof(requestedByDirectoryUserId));

        Guid outboxId = Guid.NewGuid();
        const string sql = """
                           INSERT INTO dbo.RunExportBlobPushOutbox
                           (OutboxId, RunId, TenantId, WorkspaceId, ProjectId, DestinationSasUrl,
                            RequestedByActorKey, RequestedByDirectoryUserId,
                            IncludeFnd147SecondOrderOfflineExport,
                            IncludeFnd149PortfolioCompareOfflineExport,
                            Fnd147ReleaseSha, Fnd147Product,
                            CreatedUtc)
                           VALUES (@OutboxId, @RunId, @TenantId, @WorkspaceId, @ProjectId, @DestinationSasUrl,
                                   @RequestedByActorKey, @RequestedByDirectoryUserId,
                                   @IncludeFnd147SecondOrderOfflineExport,
                                   @IncludeFnd149PortfolioCompareOfflineExport,
                                   @Fnd147ReleaseSha, @Fnd147Product,
                                   SYSUTCDATETIME());
                           """;

        await using SqlConnection connection = await connectionFactory.CreateOpenConnectionAsync(ct);
        await connection.ExecuteAsync(
            new CommandDefinition(
                sql,
                new
                {
                    OutboxId = outboxId,
                    RunId = runId,
                    TenantId = tenantId,
                    WorkspaceId = workspaceId,
                    ProjectId = projectId,
                    DestinationSasUrl = destinationSasUrl,
                    RequestedByActorKey = requestedByActorKey,
                    RequestedByDirectoryUserId = requestedByDirectoryUserId,
                    IncludeFnd147SecondOrderOfflineExport = includeFnd147SecondOrderOfflineExport,
                    IncludeFnd149PortfolioCompareOfflineExport = includeFnd149PortfolioCompareOfflineExport,
                    Fnd147ReleaseSha = fnd147ReleaseSha,
                    Fnd147Product = fnd147Product,
                },
                cancellationToken: ct));
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<RunExportBlobPushOutboxEntry>> DequeuePendingAsync(
        int maxBatch,
        int leaseDurationSeconds,
        CancellationToken ct)
    {
        int take = CoordinationOutboxRepositoryCore.ClampDequeueBatch(maxBatch);
        int lease = CoordinationOutboxRepositoryCore.ClampLeaseDurationSeconds(leaseDurationSeconds);

        const string sql = """
                           ;WITH cte AS (
                               SELECT TOP (@Take)
                                   OutboxId
                               FROM dbo.RunExportBlobPushOutbox WITH (READPAST, UPDLOCK, READCOMMITTEDLOCK)
                               WHERE ProcessedUtc IS NULL
                                 AND DeadLetteredUtc IS NULL
                                 AND RequestedByActorKey IS NOT NULL
                                 AND RequestedByDirectoryUserId IS NOT NULL
                                 AND (NextAttemptUtc IS NULL OR NextAttemptUtc <= SYSUTCDATETIME())
                                 AND (LockedUntilUtc IS NULL OR LockedUntilUtc <= SYSUTCDATETIME())
                               ORDER BY CreatedUtc ASC, OutboxId ASC)
                           UPDATE o
                               SET LockedUntilUtc = DATEADD(second, @LeaseSeconds, SYSUTCDATETIME())
                           OUTPUT inserted.OutboxId,
                                  inserted.RunId,
                                  inserted.TenantId,
                                  inserted.WorkspaceId,
                                  inserted.ProjectId,
                                  inserted.DestinationSasUrl,
                                  inserted.RequestedByActorKey,
                                  inserted.RequestedByDirectoryUserId,
                                  inserted.IncludeFnd147SecondOrderOfflineExport,
                                  inserted.IncludeFnd149PortfolioCompareOfflineExport,
                                  inserted.Fnd147ReleaseSha,
                                  inserted.Fnd147Product,
                                  inserted.CreatedUtc,
                                  inserted.AttemptCount,
                                  inserted.LockedUntilUtc,
                                  inserted.NextAttemptUtc,
                                  inserted.LastAttemptError,
                                  inserted.DeadLetteredUtc
                               FROM dbo.RunExportBlobPushOutbox AS o
                               INNER JOIN cte ON cte.OutboxId = o.OutboxId;
                           """;

        await using SqlConnection connection = await connectionFactory.CreateOpenConnectionAsync(ct);
        // A pooled session can retain Serializable. The READPAST claim must run at a compatible level.
        await using SqlTransaction transaction =
            (SqlTransaction)await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
        IEnumerable<RunExportBlobPushOutboxEntry> rows = await connection.QueryAsync<RunExportBlobPushOutboxEntry>(
            new CommandDefinition(sql, new { Take = take, LeaseSeconds = lease }, transaction, cancellationToken: ct));

        await transaction.CommitAsync(ct);
        return rows.OrderBy(row => row.CreatedUtc)
            .ThenBy(row => new System.Data.SqlTypes.SqlGuid(row.OutboxId))
            .ToList();
    }

    /// <inheritdoc />
    public async Task MarkProcessedAsync(Guid outboxId, CancellationToken ct)
    {
        const string sql = """
                           UPDATE dbo.RunExportBlobPushOutbox
                           SET ProcessedUtc = SYSUTCDATETIME(),
                               LockedUntilUtc = NULL
                           WHERE OutboxId = @OutboxId
                             AND ProcessedUtc IS NULL
                             AND DeadLetteredUtc IS NULL;
                           """;

        await using SqlConnection connection = await connectionFactory.CreateOpenConnectionAsync(ct);
        await connection.ExecuteAsync(
            new CommandDefinition(sql, new { OutboxId = outboxId }, cancellationToken: ct));
    }

    /// <inheritdoc />
    public async Task RecordBackoffAfterProcessingFailureAsync(
        Guid outboxId,
        DateTime nextAttemptUtc,
        string failedAttemptErrorSummaryTruncatedTo400,
        CancellationToken ct)
    {
        string err = AuthorityPipelineWorkErrorSummary.TruncateNullable(failedAttemptErrorSummaryTruncatedTo400);
        const string sql = """
                           UPDATE dbo.RunExportBlobPushOutbox
                           SET LockedUntilUtc = NULL,
                               AttemptCount = AttemptCount + 1,
                               NextAttemptUtc = @NextAttemptUtc,
                               LastAttemptError = @Err
                           WHERE OutboxId = @OutboxId
                             AND ProcessedUtc IS NULL
                             AND DeadLetteredUtc IS NULL;
                           """;

        await using SqlConnection connection = await connectionFactory.CreateOpenConnectionAsync(ct);
        await connection.ExecuteAsync(
            new CommandDefinition(
                sql,
                new { OutboxId = outboxId, NextAttemptUtc = CoordinationOutboxRepositoryCore.NormalizeUtc(nextAttemptUtc), Err = err },
                cancellationToken: ct));
    }

    /// <inheritdoc />
    public async Task RecordDeadLetterAsync(
        Guid outboxId,
        string failedAttemptErrorSummaryTruncatedTo400,
        CancellationToken ct)
    {
        string err = AuthorityPipelineWorkErrorSummary.TruncateNullable(failedAttemptErrorSummaryTruncatedTo400);
        const string sql = """
                           UPDATE dbo.RunExportBlobPushOutbox
                           SET LockedUntilUtc = NULL,
                               AttemptCount = AttemptCount + 1,
                               DeadLetteredUtc = SYSUTCDATETIME(),
                               LastAttemptError = @Err,
                               NextAttemptUtc = NULL
                           WHERE OutboxId = @OutboxId
                             AND ProcessedUtc IS NULL
                             AND DeadLetteredUtc IS NULL;
                           """;

        await using SqlConnection connection = await connectionFactory.CreateOpenConnectionAsync(ct);
        await connection.ExecuteAsync(
            new CommandDefinition(sql, new { OutboxId = outboxId, Err = err }, cancellationToken: ct));
    }

    /// <inheritdoc />
    public async Task<long> CountPendingAsync(CancellationToken ct)
    {
        const string sql = """
                           SELECT COUNT_BIG(1)
                           FROM dbo.RunExportBlobPushOutbox
                           WHERE ProcessedUtc IS NULL
                             AND DeadLetteredUtc IS NULL;
                           """;

        await using SqlConnection connection = await connectionFactory.CreateOpenConnectionAsync(ct);
        return await connection.ExecuteScalarAsync<long>(new CommandDefinition(sql, cancellationToken: ct));
    }

    /// <inheritdoc />
    public async Task<long> CountDeadLetteredAsync(CancellationToken ct)
    {
        const string sql = """
                           SELECT COUNT_BIG(1)
                           FROM dbo.RunExportBlobPushOutbox
                           WHERE DeadLetteredUtc IS NOT NULL
                             AND ProcessedUtc IS NULL;
                           """;

        await using SqlConnection connection = await connectionFactory.CreateOpenConnectionAsync(ct);
        return await connection.ExecuteScalarAsync<long>(new CommandDefinition(sql, cancellationToken: ct));
    }

}

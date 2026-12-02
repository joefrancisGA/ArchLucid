using System.Diagnostics.CodeAnalysis;
using ArchLucid.Core.Tenancy;

using ArchLucid.Persistence.Connections;

using Dapper;

using Microsoft.Data.SqlClient;

namespace ArchLucid.Persistence.Coordination.Diagnostics;

/// <summary>Single round-trip depth/age read for authority, retrieval, and integration outboxes.</summary>
[ExcludeFromCodeCoverage(Justification = "SQL-dependent; integration environments exercise via host.")]
[TenantScopeExempt(TenantScopeExemptReason.Operational, "Operational outbox depth metrics aggregate within tenant catalog for monitoring dashboards.")]
public sealed class DapperOutboxOperationalMetricsReader(ISqlConnectionFactory connectionFactory)
    : IOutboxOperationalMetricsReader
{
    /// <inheritdoc />
    public async Task<OutboxOperationalMetricsSnapshot> ReadSnapshotAsync(CancellationToken cancellationToken = default)
    {
        const string sql = """
                           SELECT COUNT_BIG(1) AS Cnt, MIN(CreatedUtc) AS OldestUtc
                           FROM dbo.AuthorityPipelineWorkOutbox
                           WHERE ProcessedUtc IS NULL
                             AND DeadLetteredUtc IS NULL
                             AND (NextAttemptUtc IS NULL OR NextAttemptUtc <= SYSUTCDATETIME())
                             AND (LockedUntilUtc IS NULL OR LockedUntilUtc <= SYSUTCDATETIME());

                           SELECT COUNT_BIG(1) AS Cnt
                           FROM dbo.AuthorityPipelineWorkOutbox
                           WHERE DeadLetteredUtc IS NOT NULL
                             AND ProcessedUtc IS NULL;

                           SELECT COUNT_BIG(1) AS Cnt, MIN(CreatedUtc) AS OldestUtc
                           FROM dbo.RetrievalIndexingOutbox
                           WHERE ProcessedUtc IS NULL
                             AND DeadLetteredUtc IS NULL
                             AND (NextAttemptUtc IS NULL OR NextAttemptUtc <= SYSUTCDATETIME())
                             AND (LockedUntilUtc IS NULL OR LockedUntilUtc <= SYSUTCDATETIME());

                           SELECT COUNT_BIG(1) AS Cnt
                           FROM dbo.RetrievalIndexingOutbox
                           WHERE DeadLetteredUtc IS NOT NULL
                             AND ProcessedUtc IS NULL;

                           SELECT COUNT_BIG(1) AS Cnt, MIN(CreatedUtc) AS OldestUtc
                           FROM dbo.IntegrationEventOutbox
                           WHERE ProcessedUtc IS NULL
                             AND DeadLetteredUtc IS NULL
                             AND (NextRetryUtc IS NULL OR NextRetryUtc <= SYSUTCDATETIME());

                           SELECT COUNT_BIG(1) AS Cnt
                           FROM dbo.IntegrationEventOutbox
                           WHERE DeadLetteredUtc IS NOT NULL
                             AND ProcessedUtc IS NULL;

                           SELECT COUNT_BIG(1) AS Cnt, MIN(CreatedUtc) AS OldestUtc
                           FROM dbo.RunExportBlobPushOutbox
                           WHERE ProcessedUtc IS NULL
                             AND DeadLetteredUtc IS NULL
                             AND (NextAttemptUtc IS NULL OR NextAttemptUtc <= SYSUTCDATETIME())
                             AND (LockedUntilUtc IS NULL OR LockedUntilUtc <= SYSUTCDATETIME());

                           SELECT COUNT_BIG(1) AS Cnt
                           FROM dbo.RunExportBlobPushOutbox
                           WHERE DeadLetteredUtc IS NOT NULL
                             AND ProcessedUtc IS NULL;

                           SELECT COUNT_BIG(1) AS Cnt, MIN(CreatedUtc) AS OldestUtc
                           FROM dbo.PostCommitProjectionOutbox
                           WHERE ProcessedUtc IS NULL
                             AND DeadLetteredUtc IS NULL
                             AND (NextAttemptUtc IS NULL OR NextAttemptUtc <= SYSUTCDATETIME())
                             AND (LockedUntilUtc IS NULL OR LockedUntilUtc <= SYSUTCDATETIME());

                           SELECT COUNT_BIG(1) AS Cnt
                           FROM dbo.PostCommitProjectionOutbox
                           WHERE DeadLetteredUtc IS NOT NULL
                             AND ProcessedUtc IS NULL;
                           """;

        await using SqlConnection connection = await connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        SqlMapper.GridReader multi = await connection.QueryMultipleAsync(
            new CommandDefinition(sql, cancellationToken: cancellationToken));

        Row authorityActionable = (await multi.ReadAsync<Row>()).FirstOrDefault() ?? new Row();
        DeadRow authorityDead = (await multi.ReadAsync<DeadRow>()).FirstOrDefault() ?? new DeadRow();
        Row retrievalActionable = (await multi.ReadAsync<Row>()).FirstOrDefault() ?? new Row();
        DeadRow retrievalDead = (await multi.ReadAsync<DeadRow>()).FirstOrDefault() ?? new DeadRow();
        Row integration = (await multi.ReadAsync<Row>()).FirstOrDefault() ?? new Row();
        DeadRow integrationDead = (await multi.ReadAsync<DeadRow>()).FirstOrDefault() ?? new DeadRow();
        Row runExportActionable = (await multi.ReadAsync<Row>()).FirstOrDefault() ?? new Row();
        DeadRow runExportDead = (await multi.ReadAsync<DeadRow>()).FirstOrDefault() ?? new DeadRow();
        Row postCommitProjectionActionable = (await multi.ReadAsync<Row>()).FirstOrDefault() ?? new Row();
        DeadRow postCommitProjectionDead = (await multi.ReadAsync<DeadRow>()).FirstOrDefault() ?? new DeadRow();

        DateTime utcNow = TimeProvider.System.UtcNowDateTime();

        return new OutboxOperationalMetricsSnapshot
        {
            AuthorityPipelineWorkPending = authorityActionable.Cnt,
            AuthorityPipelineWorkDeadLetter = authorityDead.Cnt,
            AuthorityPipelineWorkOldestPendingAgeSeconds = AgeSeconds(authorityActionable.OldestUtc, utcNow),
            RetrievalIndexingOutboxPending = retrievalActionable.Cnt,
            RetrievalIndexingOutboxOldestPendingAgeSeconds = AgeSeconds(retrievalActionable.OldestUtc, utcNow),
            RetrievalIndexingOutboxDeadLetter = retrievalDead.Cnt,
            IntegrationEventOutboxPublishPending = integration.Cnt,
            IntegrationEventOutboxDeadLetter = integrationDead.Cnt,
            IntegrationEventOutboxOldestActionablePendingAgeSeconds = AgeSeconds(integration.OldestUtc, utcNow),
            RunExportBlobPushOutboxPending = runExportActionable.Cnt,
            RunExportBlobPushOutboxDeadLetter = runExportDead.Cnt,
            RunExportBlobPushOutboxOldestPendingAgeSeconds = AgeSeconds(runExportActionable.OldestUtc, utcNow),
            PostCommitProjectionOutboxPending = postCommitProjectionActionable.Cnt,
            PostCommitProjectionOutboxDeadLetter = postCommitProjectionDead.Cnt,
            PostCommitProjectionOutboxOldestPendingAgeSeconds =
                AgeSeconds(postCommitProjectionActionable.OldestUtc, utcNow)
        };
    }

    private static double AgeSeconds(DateTime? oldestUtc, DateTime utcNow)
    {
        if (!oldestUtc.HasValue)
            return 0;


        double seconds = (utcNow - CoordinationOutboxRepositoryCore.NormalizeUtc(oldestUtc.Value)).TotalSeconds;

        return seconds < 0 ? 0 : seconds;
    }

    [SuppressMessage("ReSharper", "UnusedAutoPropertyAccessor.Local", Justification = "Dapper.")]
    private sealed class Row
    {
        public long Cnt
        {
            get;
            init;
        }

        public DateTime? OldestUtc
        {
            get;
            init;
        }
    }

    [SuppressMessage("ReSharper", "UnusedAutoPropertyAccessor.Local", Justification = "Dapper.")]
    private sealed class DeadRow
    {
        public long Cnt
        {
            get;
            init;
        }
    }
}

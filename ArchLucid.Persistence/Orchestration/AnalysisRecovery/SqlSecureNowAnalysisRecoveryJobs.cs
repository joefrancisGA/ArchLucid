using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Tenancy;
using ArchLucid.Persistence.Connections;

using Dapper;

using Microsoft.Data.SqlClient;

namespace ArchLucid.Persistence.Orchestration.AnalysisRecovery;

/// <summary>Queue of immutable post-materialization admissions in the tenant catalog.</summary>
public sealed class SqlSecureNowAnalysisRecoveryJobs(ISqlConnectionFactory factory, IScopeContextProvider scopeProvider)
    : ISecureNowAnalysisRecoveryJobs
{
    private const string Key = """
        TenantId = @TenantId AND WorkspaceId = @WorkspaceId AND ProjectId = @ProjectId AND SnapshotId = @SnapshotId
        """;

    public async Task<SecureNowAnalysisRecoveryJob> AdmitAsync(
        ProjectScopeKey scope, Guid snapshotId, string? subscriptionId, bool fullRecompute, string inputVersion,
        DateTime admittedUtc, DateTime deadlineUtc, CancellationToken ct)
    {
        DemandScope(scope);
        await using SqlConnection db = await factory.CreateOpenConnectionAsync(ct);
        await using SqlTransaction tx = (SqlTransaction)await db.BeginTransactionAsync(ct);
        const string sql = $"""
            IF NOT EXISTS (SELECT 1 FROM dbo.SecureNowAnalysisRecoveryJobs WITH (UPDLOCK, HOLDLOCK) WHERE {Key})
                INSERT dbo.SecureNowAnalysisRecoveryJobs
                    (TenantId, WorkspaceId, ProjectId, SnapshotId, SubscriptionId, FullRecompute,
                     InputVersion, AdmittedUtc, DeadlineUtc)
                VALUES (@TenantId, @WorkspaceId, @ProjectId, @SnapshotId, @SubscriptionId, @FullRecompute,
                        @InputVersion, @AdmittedUtc, @DeadlineUtc);
            SELECT * FROM dbo.SecureNowAnalysisRecoveryJobs WHERE {Key};
            """;
        SecureNowAnalysisRecoveryJob job = await db.QuerySingleAsync<SecureNowAnalysisRecoveryJob>(
            new CommandDefinition(sql, new
            {
                scope.TenantId, scope.WorkspaceId, scope.ProjectId, SnapshotId = snapshotId,
                SubscriptionId = subscriptionId, FullRecompute = fullRecompute,
                InputVersion = inputVersion, AdmittedUtc = admittedUtc, DeadlineUtc = deadlineUtc
            }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);

        return job;
    }

    // Scheduled infrastructure alone enumerates opaque admissions within the active tenant.
    [TenantScopeExempt(TenantScopeExemptReason.Operational,
        "Lists admitted jobs within the selected active tenant catalog; each job is rebound to its saved project before execution.")]
    public async Task<IReadOnlyList<SecureNowAnalysisRecoveryJob>> ListPendingAsync(Guid tenantId, CancellationToken ct)
    {
        if (tenantId == Guid.Empty || scopeProvider.GetCurrentScope().TenantId != tenantId)
            throw new InvalidOperationException("SecureNow recovery requires the selected tenant catalog.");

        await using SqlConnection db = await factory.CreateOpenConnectionAsync(ct);
        const string sql = """
            SELECT TOP (4) j.*
            FROM dbo.SecureNowAnalysisRecoveryJobs j
            LEFT JOIN dbo.AnalysisStageRecovery claim
              ON claim.TenantId = j.TenantId AND claim.WorkspaceId = j.WorkspaceId AND claim.ProjectId = j.ProjectId
             AND claim.Pipeline = N'securenow' AND claim.RunId = j.SnapshotId AND claim.Stage = N'job'
            WHERE j.TenantId = @TenantId AND j.Outcome IS NULL
              AND (claim.LeaseUntilUtc IS NULL OR claim.LeaseUntilUtc <= SYSUTCDATETIME())
            ORDER BY j.AdmittedUtc, j.SnapshotId;
            """;

        return (await db.QueryAsync<SecureNowAnalysisRecoveryJob>(
            new CommandDefinition(sql, new { TenantId = tenantId }, cancellationToken: ct))).AsList();
    }

    [TenantScopeExempt(TenantScopeExemptReason.Operational,
        "Repairs missing admissions only in the selected active tenant catalog, with exact project and subscription binding.")]
    public async Task<IReadOnlyList<SecureNowAnalysisRecoveryJob>> ReconcileInventoryAdmissionsAsync(
        Guid tenantId, SecureNowAnalysisRecoveryAdmission admission, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(admission);
        // This capability belongs to the selected tenant worker, never a request/project or an external delivery.
        ScopeContext current = scopeProvider.GetCurrentScope();
        if (tenantId == Guid.Empty || current.TenantId != tenantId || current.WorkspaceId != Guid.Empty || current.ProjectId != Guid.Empty)
            throw new InvalidOperationException("Inventory reconciliation requires the selected tenant-worker scope.");

        await using SqlConnection db = await factory.CreateOpenConnectionAsync(ct);
        await using SqlTransaction tx = (SqlTransaction)await db.BeginTransactionAsync(ct);
        var recovered = await db.QueryAsync<SecureNowAnalysisRecoveryJob>(
            new CommandDefinition(ReconcileInventoryAdmissionsSql, new
            {
                TenantId = tenantId, admission.FullRecompute, admission.InputVersion, admission.RunTimeoutSeconds,
                SucceededStatus = (int)AzureInventoryCaptureStatus.Succeeded,
                PartialStatus = (int)AzureInventoryCaptureStatus.Partial,
            }, tx, commandTimeout: 15, cancellationToken: ct)).ConfigureAwait(false);
        await tx.CommitAsync(ct);
        return recovered.AsList();
    }

    // The durable primary key is also the idempotency key used by materialization. Not admitting another job
    // is intentional even if the existing job is terminal: repair must not reset a prior deadline or retry budget.
    internal const string ReconcileInventoryAdmissionsSql = """
        DECLARE @Now datetime2(7) = SYSUTCDATETIME();
        DECLARE @Empty uniqueidentifier = '00000000-0000-0000-0000-000000000000';
        DECLARE @Capacity int = 8 - (
            SELECT COUNT(*) FROM (
                SELECT TOP (8) SnapshotId
                FROM dbo.SecureNowAnalysisRecoveryJobs
                WHERE TenantId = @TenantId AND Outcome IS NULL
            ) queued
        );
        IF @Capacity > 4 SET @Capacity = 4;

        DECLARE @inserted TABLE
        (
            TenantId UNIQUEIDENTIFIER NOT NULL,
            WorkspaceId UNIQUEIDENTIFIER NOT NULL,
            ProjectId UNIQUEIDENTIFIER NOT NULL,
            SnapshotId UNIQUEIDENTIFIER NOT NULL,
            SubscriptionId NVARCHAR(128) NULL,
            FullRecompute BIT NOT NULL,
            InputVersion CHAR(64) NOT NULL,
            AdmittedUtc DATETIME2(7) NOT NULL,
            DeadlineUtc DATETIME2(7) NOT NULL,
            Outcome NVARCHAR(16) NULL
        );

        IF @Capacity > 0
        BEGIN
            INSERT dbo.SecureNowAnalysisRecoveryJobs
                (TenantId, WorkspaceId, ProjectId, SnapshotId, SubscriptionId, FullRecompute,
                 InputVersion, AdmittedUtc, DeadlineUtc)
            OUTPUT INSERTED.TenantId, INSERTED.WorkspaceId, INSERTED.ProjectId, INSERTED.SnapshotId,
                   INSERTED.SubscriptionId, INSERTED.FullRecompute, INSERTED.InputVersion,
                   INSERTED.AdmittedUtc, INSERTED.DeadlineUtc, INSERTED.Outcome
              INTO @inserted
            SELECT TOP (@Capacity) s.TenantId, s.WorkspaceId, s.ProjectId, s.SnapshotId, s.SubscriptionId,
                   @FullRecompute, @InputVersion, @Now, DATEADD(second, @RunTimeoutSeconds, @Now)
            FROM dbo.AzureInventorySnapshots s
            INNER JOIN dbo.Projects p ON p.Id = s.ProjectId AND p.TenantId = s.TenantId
                AND p.WorkspaceId = s.WorkspaceId AND p.IsDeleted = 0
            WHERE s.TenantId = @TenantId
              AND s.WorkspaceId <> @Empty AND s.ProjectId <> @Empty AND s.SnapshotId <> @Empty
              AND s.CaptureStatus = @SucceededStatus AND s.ErrorCount = 0 AND s.CompletenessScore = 1
              AND DATALENGTH(s.ContentHashSha256) = 32 AND s.CapturedUtc <= @Now
              AND DATALENGTH(s.SubscriptionId) = 72
              AND TRY_CONVERT(uniqueidentifier, s.SubscriptionId) <> @Empty
              AND NOT EXISTS (
                  SELECT 1 FROM dbo.AzureInventorySnapshots newer
                  WHERE newer.TenantId = s.TenantId AND newer.WorkspaceId = s.WorkspaceId AND newer.ProjectId = s.ProjectId
                    AND newer.SnapshotId <> s.SnapshotId
                    AND DATALENGTH(newer.SubscriptionId) = 72
                    AND TRY_CONVERT(uniqueidentifier, newer.SubscriptionId) = TRY_CONVERT(uniqueidentifier, s.SubscriptionId)
                    AND newer.CaptureStatus IN (@SucceededStatus, @PartialStatus)
                    AND (newer.CapturedUtc >= s.CapturedUtc
                         OR (newer.CapturedUtc IS NULL AND newer.UpdatedUtc >= s.UpdatedUtc))
              )
              AND NOT EXISTS (
                  SELECT 1 FROM dbo.SecureNowAnalysisRecoveryJobs j WITH (UPDLOCK, HOLDLOCK)
                  WHERE j.TenantId = s.TenantId AND j.WorkspaceId = s.WorkspaceId AND j.ProjectId = s.ProjectId
                    AND j.SnapshotId = s.SnapshotId
              )
            ORDER BY s.UpdatedUtc, s.SnapshotId;
        END;

        DECLARE @Remaining int = @Capacity - (SELECT COUNT(*) FROM @inserted);

        IF @Remaining > 0
          AND OBJECT_ID(N'dbo.InventoryChangeDeliveryCheckpointApplied', N'U') IS NOT NULL
        BEGIN
            INSERT dbo.SecureNowAnalysisRecoveryJobs
                (TenantId, WorkspaceId, ProjectId, SnapshotId, SubscriptionId, FullRecompute,
                 InputVersion, AdmittedUtc, DeadlineUtc)
            OUTPUT INSERTED.TenantId, INSERTED.WorkspaceId, INSERTED.ProjectId, INSERTED.SnapshotId,
                   INSERTED.SubscriptionId, INSERTED.FullRecompute, INSERTED.InputVersion,
                   INSERTED.AdmittedUtc, INSERTED.DeadlineUtc, INSERTED.Outcome
              INTO @inserted
            SELECT TOP (@Remaining) s.TenantId, s.WorkspaceId, s.ProjectId, s.SnapshotId, s.SubscriptionId,
                   @FullRecompute, @InputVersion, @Now, DATEADD(second, @RunTimeoutSeconds, @Now)
            FROM dbo.InventoryChangeDeliveryCheckpointApplied obs
            INNER JOIN dbo.AzureInventorySnapshots s ON s.TenantId = obs.TenantId
                AND s.WorkspaceId = obs.WorkspaceId AND s.ProjectId = obs.ProjectId
                AND s.SubscriptionId = obs.SubscriptionId
                AND LOWER(obs.ObservationId) = LOWER(CONVERT(nvarchar(36), s.SnapshotId))
            INNER JOIN dbo.Projects p ON p.Id = s.ProjectId AND p.TenantId = s.TenantId
                AND p.WorkspaceId = s.WorkspaceId AND p.IsDeleted = 0
            WHERE s.TenantId = @TenantId
              AND s.WorkspaceId <> @Empty AND s.ProjectId <> @Empty AND s.SnapshotId <> @Empty
              AND s.CaptureStatus = @SucceededStatus AND s.ErrorCount = 0 AND s.CompletenessScore = 1
              AND DATALENGTH(s.ContentHashSha256) = 32 AND s.CapturedUtc <= @Now
              AND DATALENGTH(s.SubscriptionId) = 72
              AND TRY_CONVERT(uniqueidentifier, s.SubscriptionId) <> @Empty
              AND NOT EXISTS (
                  SELECT 1 FROM dbo.AzureInventorySnapshots newer
                  WHERE newer.TenantId = s.TenantId AND newer.WorkspaceId = s.WorkspaceId AND newer.ProjectId = s.ProjectId
                    AND newer.SnapshotId <> s.SnapshotId
                    AND DATALENGTH(newer.SubscriptionId) = 72
                    AND TRY_CONVERT(uniqueidentifier, newer.SubscriptionId) = TRY_CONVERT(uniqueidentifier, s.SubscriptionId)
                    AND newer.CaptureStatus IN (@SucceededStatus, @PartialStatus)
                    AND (newer.CapturedUtc >= s.CapturedUtc
                         OR (newer.CapturedUtc IS NULL AND newer.UpdatedUtc >= s.UpdatedUtc))
              )
              AND NOT EXISTS (
                  SELECT 1 FROM dbo.SecureNowAnalysisRecoveryJobs j WITH (UPDLOCK, HOLDLOCK)
                  WHERE j.TenantId = s.TenantId AND j.WorkspaceId = s.WorkspaceId AND j.ProjectId = s.ProjectId
                    AND j.SnapshotId = s.SnapshotId
              )
              AND NOT EXISTS (
                  SELECT 1 FROM @inserted already WHERE already.SnapshotId = s.SnapshotId
              )
            ORDER BY obs.Ordinal, s.SnapshotId;
        END;

        SELECT TenantId, WorkspaceId, ProjectId, SnapshotId, SubscriptionId, FullRecompute, InputVersion,
               AdmittedUtc, DeadlineUtc, Outcome
        FROM @inserted;
        """;

    public async Task<SecureNowAnalysisRecoveryJob?> TryGetAsync(ProjectScopeKey scope, Guid snapshotId, CancellationToken ct)
    {
        DemandScope(scope);
        await using SqlConnection db = await factory.CreateOpenConnectionAsync(ct);
        const string sql = $"SELECT * FROM dbo.SecureNowAnalysisRecoveryJobs WHERE {Key};";

        return await db.QuerySingleOrDefaultAsync<SecureNowAnalysisRecoveryJob>(
            new CommandDefinition(sql, new { scope.TenantId, scope.WorkspaceId, scope.ProjectId, SnapshotId = snapshotId },
                cancellationToken: ct));
    }

    public async Task RecordOutcomeAsync(SecureNowAnalysisRecoveryJob job, string outcome, CancellationToken ct)
    {
        ProjectScopeKey scope = ProjectScopeKey.Create(job.TenantId, job.WorkspaceId, job.ProjectId);
        DemandScope(scope);
        await using SqlConnection db = await factory.CreateOpenConnectionAsync(ct);
        const string sql = $"""
            UPDATE dbo.SecureNowAnalysisRecoveryJobs SET Outcome = @Outcome
             WHERE {Key} AND Outcome IS NULL AND InputVersion = @InputVersion
               AND ((@Outcome = N'timed_out' AND DeadlineUtc <= SYSUTCDATETIME())
                OR EXISTS (SELECT 1 FROM dbo.AnalysisStageRecovery
                   WHERE TenantId = @TenantId AND WorkspaceId = @WorkspaceId AND ProjectId = @ProjectId
                     AND RunId = @SnapshotId AND Pipeline = N'securenow' AND Stage = N'job'
                     AND InputVersion = @InputVersion
                     AND State = CASE WHEN @Outcome = N'succeeded' THEN N'succeeded' ELSE N'failed' END));
            """;
        await db.ExecuteAsync(new CommandDefinition(sql, new
        {
            job.TenantId, job.WorkspaceId, job.ProjectId, job.SnapshotId, job.InputVersion, Outcome = outcome
        }, cancellationToken: ct));
    }

    private void DemandScope(ProjectScopeKey scope)
    {
        ScopeContext active = scopeProvider.GetCurrentScope();

        if (!scope.Matches(active.TenantId, active.WorkspaceId, active.ProjectId))
            throw new InvalidOperationException("SecureNow recovery requires the active project scope.");
    }
}

using System.Security.Cryptography;
using System.Text;

using ArchLucid.Application.InfraEvidence;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Connections;
using ArchLucid.Persistence.InfraEvidence;
using ArchLucid.Persistence.Orchestration.AnalysisRecovery;
using ArchLucid.Persistence.Tests.Support;

using Dapper;

using Microsoft.Data.SqlClient;

namespace ArchLucid.Persistence.Tests.InfraEvidence;

[Collection(nameof(SqlServerPersistenceCollection))]
[Trait("Category", "SqlServerContainer")]
public sealed class SqlInventoryChangeReconciliationTests(SqlServerPersistenceFixture fixture)
{
    [SkippableFact]
    public async Task Missing_inventory_handoff_recovers_once_without_using_stale_partial_or_foreign_captures()
    {
        Skip.IfNot(fixture.IsSqlServerAvailable, SqlServerPersistenceFixture.SqlServerUnavailableSkipReason);

        await using SqlConnection seed = new(fixture.ConnectionString);
        await seed.OpenAsync();
        Guid tenant = Guid.NewGuid(), otherTenant = Guid.NewGuid(), workspace = Guid.NewGuid(), otherWorkspace = Guid.NewGuid();
        Guid project = Guid.NewGuid(), otherProject = Guid.NewGuid(), deletedProject = Guid.NewGuid();
        try
        {
            await SeedProjectAsync(seed, tenant, workspace, project);
            await SeedProjectAsync(seed, otherTenant, otherWorkspace, otherProject);
            await seed.ExecuteAsync("""
                INSERT dbo.Projects (Id, TenantId, WorkspaceId, Name, IsDeleted)
                VALUES (@deletedProject, @tenant, @workspace, N'deleted test project', 1);
                """, new { deletedProject, tenant, workspace });

            var captureTime = new DateTime(2025, 1, 2, 0, 0, 0, DateTimeKind.Utc);
            string sameSubscription = Guid.NewGuid().ToString("D");
            Guid current = await SeedSnapshotAsync(seed, tenant, workspace, project, sameSubscription, captureTime);
            // This old capture was inserted after the current one. Arrival/update time cannot override capture order.
            await SeedSnapshotAsync(seed, tenant, workspace, project, sameSubscription.ToUpperInvariant(), captureTime.AddMinutes(-1));
            string partialSubscription = Guid.NewGuid().ToString("D");
            await SeedSnapshotAsync(seed, tenant, workspace, project, partialSubscription, captureTime);
            await SeedSnapshotAsync(seed, tenant, workspace, project, partialSubscription, captureTime.AddMinutes(1), partial: true);
            string tiedSubscription = Guid.NewGuid().ToString("D");
            await SeedSnapshotAsync(seed, tenant, workspace, project, tiedSubscription, captureTime);
            await SeedSnapshotAsync(seed, tenant, workspace, project, tiedSubscription, captureTime);
            await SeedSnapshotAsync(seed, tenant, workspace, deletedProject, sameSubscription, captureTime);
            await SeedSnapshotAsync(seed, otherTenant, otherWorkspace, otherProject, sameSubscription, captureTime.AddHours(1));

            var time = new SecureNowAnalysisRecoveryAdmission(new string('A', 64), false, 120);
            SqlConnectionFactory factory = new(fixture.ConnectionString);
            var scoped = new FixedPersistenceScopeContextProvider(new ScopeContext { TenantId = tenant });
            var first = new SqlSecureNowAnalysisRecoveryJobs(factory, scoped);
            var restarted = new SqlSecureNowAnalysisRecoveryJobs(factory, scoped);
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                first.ReconcileInventoryAdmissionsAsync(otherTenant, time, CancellationToken.None));
            var projectCaller = new SqlSecureNowAnalysisRecoveryJobs(factory, new FixedPersistenceScopeContextProvider(
                new ScopeContext { TenantId = tenant, WorkspaceId = workspace, ProjectId = project }));
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                projectCaller.ReconcileInventoryAdmissionsAsync(tenant, time, CancellationToken.None));

            var repair = Assert.Single(await first.ReconcileInventoryAdmissionsAsync(tenant, time, CancellationToken.None));
            Assert.Equal(current, repair.SnapshotId);
            Assert.Equal(project, repair.ProjectId);
            Assert.Equal(sameSubscription, repair.SubscriptionId);
            Assert.Equal(time.InputVersion, repair.InputVersion);
            Assert.Equal(TimeSpan.FromSeconds(120), repair.DeadlineUtc - repair.AdmittedUtc);

            // The subsequent drain (including after a process restart) uses the saved checkpoint, not a new deadline.
            var pending = Assert.Single(await restarted.ListPendingAsync(tenant, CancellationToken.None));
            Assert.Equal(repair.SnapshotId, pending.SnapshotId);
            Assert.Equal(repair.DeadlineUtc, pending.DeadlineUtc);
            Assert.Empty(await restarted.ReconcileInventoryAdmissionsAsync(tenant, time, CancellationToken.None));
            Assert.Equal(1, await seed.ExecuteScalarAsync<int>(
                "SELECT COUNT(*) FROM dbo.SecureNowAnalysisRecoveryJobs WHERE TenantId = @tenant;", new { tenant }));
            Assert.Equal(7, await seed.ExecuteScalarAsync<int>(
                "SELECT COUNT(*) FROM dbo.AzureInventorySnapshots WHERE TenantId = @tenant;", new { tenant }));

            // Fill the existing analysis backlog. Gap recovery must not increase it while under backpressure.
            var projectKey = ProjectScopeKey.Create(tenant, workspace, project);
            for (int i = 0; i < 7; i++)
            {
                string subscription = Guid.NewGuid().ToString("D");
                Guid added = await SeedSnapshotAsync(seed, tenant, workspace, project, subscription, captureTime);
                await projectCaller.AdmitAsync(projectKey, added, subscription, false, time.InputVersion,
                    repair.AdmittedUtc, repair.DeadlineUtc, CancellationToken.None);
            }

            Guid waiting = await SeedSnapshotAsync(seed, tenant, workspace, project, Guid.NewGuid().ToString("D"), captureTime);
            Assert.Empty(await restarted.ReconcileInventoryAdmissionsAsync(tenant, time, CancellationToken.None));
            Assert.Equal(8, await seed.ExecuteScalarAsync<int>(
                "SELECT COUNT(*) FROM dbo.SecureNowAnalysisRecoveryJobs WHERE TenantId = @tenant;", new { tenant }));

            // Terminal admissions (simulated fixture transition) remain recorded and are not silently retried.
            await seed.ExecuteAsync("""
                UPDATE dbo.SecureNowAnalysisRecoveryJobs SET Outcome = N'failed' WHERE TenantId = @tenant;
                """, new { tenant });
            Assert.Equal(waiting, Assert.Single(await first.ReconcileInventoryAdmissionsAsync(tenant, time, CancellationToken.None)).SnapshotId);
            Assert.Equal(8, await seed.ExecuteScalarAsync<int>(
                "SELECT COUNT(*) FROM dbo.SecureNowAnalysisRecoveryJobs WHERE TenantId = @tenant AND Outcome = N'failed';", new { tenant }));
        }
        finally
        {
            await seed.ExecuteAsync("""
                DELETE FROM dbo.SecureNowAnalysisRecoveryJobs WHERE TenantId IN (@tenant, @otherTenant);
                DELETE FROM dbo.AzureInventorySnapshots WHERE TenantId IN (@tenant, @otherTenant);
                DELETE FROM dbo.AzureExtractorPackages WHERE TenantId IN (@tenant, @otherTenant);
                DELETE FROM dbo.Projects WHERE TenantId IN (@tenant, @otherTenant);
                DELETE FROM dbo.TenantWorkspaces WHERE TenantId IN (@tenant, @otherTenant);
                DELETE FROM dbo.Tenants WHERE Id IN (@tenant, @otherTenant);
                """, new { tenant, otherTenant });
        }
    }

    [SkippableFact]
    public async Task Duplicate_and_late_delivery_converges_on_the_independent_full_inventory()
    {
        Skip.IfNot(fixture.IsSqlServerAvailable, SqlServerPersistenceFixture.SqlServerUnavailableSkipReason);

        await using SqlConnection seed = new(fixture.ConnectionString);
        await seed.OpenAsync();
        ScopeContext scope = new() { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() };
        ScopeContext reference = new() { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() };
        Guid tenant = scope.TenantId, otherTenant = reference.TenantId;
        string subscription = Guid.NewGuid().ToString("D");
        DateTime recent = new(2025, 1, 2, 0, 0, 0, DateTimeKind.Utc);
        SqlConnectionFactory factory = new(fixture.ConnectionString);
        var snapshots = new SqlAzureInventorySnapshotRepository(factory);
        var workerScope = new FixedPersistenceScopeContextProvider(new ScopeContext { TenantId = tenant });
        var worker = new SqlSecureNowAnalysisRecoveryJobs(factory, workerScope);
        var admission = new SecureNowAnalysisRecoveryAdmission(new string('A', 64), false, 120);

        try
        {
            await SeedProjectAsync(seed, tenant, scope.WorkspaceId, scope.ProjectId);
            await SeedProjectAsync(seed, otherTenant, reference.WorkspaceId, reference.ProjectId);

            // The trusted complete observation is an independent fixture, not rebuilt from delivery rows.
            Guid oracle = await CaptureAsync(reference, recent, ["new-gateway", "shared-vault"]);
            Guid latest = await CaptureAsync(scope, recent, ["shared-vault", "new-gateway"]);
            var repaired = Assert.Single(await worker.ReconcileInventoryAdmissionsAsync(tenant, admission, CancellationToken.None));
            Assert.Equal(latest, repaired.SnapshotId);
            var originalRows = await ReadAsync(scope, repaired.SnapshotId);

            // A delayed capture has the same row count but includes an asset retired before the full observation.
            Guid late = await CaptureAsync(scope, recent.AddMinutes(-10), ["shared-vault", "retired-gateway"]);
            var lateRows = await ReadAsync(scope, late);
            var expected = await ReadAsync(reference, oracle);
            string[] fullInventory = Identities(expected);
            Assert.Equal(new[] { ArmId("new-gateway"), ArmId("shared-vault") }, fullInventory);
            Assert.Equal(expected.Count, lateRows.Count);
            Assert.Contains(lateRows, row => row.AzureResourceId == ArmId("retired-gateway"));

            // Re-delivery uses new storage row IDs and proposes a different admission budget.
            // The pinned observation and original analysis deadline must both survive replay.
            await MaterializeAsync(scope, latest, ["shared-vault", "new-gateway"],
                new SecureNowAnalysisRecoveryAdmission(new string('B', 64), true, 600));
            var restarted = new SqlSecureNowAnalysisRecoveryJobs(factory, workerScope);
            Assert.Empty(await restarted.ReconcileInventoryAdmissionsAsync(tenant, admission, CancellationToken.None));
            var pending = Assert.Single(await restarted.ListPendingAsync(tenant, CancellationToken.None));
            Assert.Equal(latest, pending.SnapshotId);
            Assert.Equal(repaired.InputVersion, pending.InputVersion);
            Assert.Equal(repaired.DeadlineUtc, pending.DeadlineUtc);
            Assert.Equal(1, await seed.ExecuteScalarAsync<int>(
                "SELECT COUNT(*) FROM dbo.SecureNowAnalysisRecoveryJobs WHERE TenantId = @tenant;", new { tenant }));

            var reconciled = await ReadAsync(scope, pending.SnapshotId);
            Assert.Equal(fullInventory, Identities(reconciled));
            Assert.Equal(originalRows.Select(row => row.ResourceRowId).Order(),
                reconciled.Select(row => row.ResourceRowId).Order());
        }
        finally
        {
            await seed.ExecuteAsync("""
                DELETE FROM dbo.SecureNowAnalysisRecoveryJobs WHERE TenantId IN (@tenant, @otherTenant);
                DELETE FROM dbo.AzureInventoryResources WHERE TenantId IN (@tenant, @otherTenant);
                DELETE FROM dbo.AzureInventorySnapshots WHERE TenantId IN (@tenant, @otherTenant);
                DELETE FROM dbo.AzureExtractorPackages WHERE TenantId IN (@tenant, @otherTenant);
                DELETE FROM dbo.Projects WHERE TenantId IN (@tenant, @otherTenant);
                DELETE FROM dbo.TenantWorkspaces WHERE TenantId IN (@tenant, @otherTenant);
                DELETE FROM dbo.Tenants WHERE Id IN (@tenant, @otherTenant);
                """, new { tenant, otherTenant });
        }

        async Task<Guid> CaptureAsync(ScopeContext owner, DateTime capturedUtc, string[] names)
        {
            Guid snapshot = await SeedSnapshotAsync(seed, owner.TenantId, owner.WorkspaceId, owner.ProjectId,
                subscription, capturedUtc);
            await MaterializeAsync(owner, snapshot, names);
            return snapshot;
        }

        Task MaterializeAsync(ScopeContext owner, Guid snapshot, string[] names, SecureNowAnalysisRecoveryAdmission? delivery = null) =>
            snapshots.MaterializeSnapshotAsync(owner, snapshot, new AzureInventorySnapshotMaterializeWriteRequest
            {
                AnalysisRecovery = delivery,
                CaptureStatus = AzureInventoryCaptureStatus.Succeeded,
                CompletenessScore = 1m,
                ResourceCount = names.Length,
                ContentHashSha256 = SHA256.HashData(Encoding.UTF8.GetBytes(string.Join("\n", names.Order(StringComparer.Ordinal)))),
                Resources = names.Select(name => new AzureInventoryResourceRecord
                {
                    ResourceRowId = Guid.NewGuid(),
                    SnapshotId = snapshot,
                    TenantId = owner.TenantId,
                    CloudResourceId = Guid.NewGuid(),
                    AzureResourceId = ArmId(name),
                    ResourceType = "Microsoft.Network/privateEndpoints",
                    SubscriptionId = subscription,
                }).ToArray(),
            });

        async Task<IReadOnlyList<AzureInventoryResourceRecord>> ReadAsync(ScopeContext owner, Guid snapshot)
        {
            var rows = await snapshots.ListResourcesBySnapshotIdAsync(owner, snapshot);
            Assert.NotNull(rows);
            return rows;
        }

        string ArmId(string name) =>
            $"/subscriptions/{subscription}/resourceGroups/fnd124/providers/Microsoft.Network/privateEndpoints/{name}";

            static string[] Identities(IReadOnlyList<AzureInventoryResourceRecord> rows) =>
            rows.Select(row => row.AzureResourceId).Order(StringComparer.Ordinal).ToArray();
    }

    [SkippableFact]
    public async Task Materialize_records_delivery_checkpoint_and_repair_can_re_admit_after_job_loss()
    {
        Skip.IfNot(fixture.IsSqlServerAvailable, SqlServerPersistenceFixture.SqlServerUnavailableSkipReason);

        await using SqlConnection seed = new(fixture.ConnectionString);
        await seed.OpenAsync();
        Guid tenant = Guid.NewGuid();
        ScopeContext scope = new() { TenantId = tenant, WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() };
        string subscription = Guid.NewGuid().ToString("D");
        var admission = new SecureNowAnalysisRecoveryAdmission(new string('C', 64), false, 120);
        SqlConnectionFactory factory = new(fixture.ConnectionString);
        SqlAzureInventorySnapshotRepository snapshots = new(factory);
        SqlSecureNowAnalysisRecoveryJobs jobs = new(factory, new FixedPersistenceScopeContextProvider(scope));

        try
        {
            await SeedProjectAsync(seed, tenant, scope.WorkspaceId, scope.ProjectId);
            Guid snapshot = await SeedSnapshotAsync(seed, tenant, scope.WorkspaceId, scope.ProjectId, subscription,
                new DateTime(2025, 1, 3, 0, 0, 0, DateTimeKind.Utc));
            byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes("vault-only"));

            await snapshots.MaterializeSnapshotAsync(scope, snapshot, new AzureInventorySnapshotMaterializeWriteRequest
            {
                AnalysisRecovery = admission,
                DeliveryCheckpoint = InventoryChangeDeliveryObservationFactory.ForMaterializedCapture(
                    snapshot, hash, AzureInventoryCaptureStatus.Succeeded, subscription, 1),
                CaptureStatus = AzureInventoryCaptureStatus.Succeeded,
                CompletenessScore = 1m,
                ResourceCount = 1,
                ContentHashSha256 = hash,
                SubscriptionId = subscription,
                Resources =
                [
                    new AzureInventoryResourceRecord
                    {
                        ResourceRowId = Guid.NewGuid(),
                        SnapshotId = snapshot,
                        TenantId = tenant,
                        CloudResourceId = Guid.NewGuid(),
                        AzureResourceId = $"/subscriptions/{subscription}/resourceGroups/rg/providers/Microsoft.Network/privateEndpoints/vault",
                        ResourceType = "Microsoft.Network/privateEndpoints",
                        SubscriptionId = subscription,
                    },
                ],
            });

            int checkpointRows = await seed.ExecuteScalarAsync<int>(
                """
                SELECT COUNT(*) FROM dbo.InventoryChangeDeliveryCheckpointApplied
                WHERE TenantId = @TenantId AND ObservationId = @ObservationId;
                """,
                new { scope.TenantId, ObservationId = snapshot.ToString("D") });
            Assert.Equal(1, checkpointRows);

            SecureNowAnalysisRecoveryJob? admitted = await jobs.TryGetAsync(
                ProjectScopeKey.From(scope), snapshot, CancellationToken.None);
            Assert.NotNull(admitted);

            await seed.ExecuteAsync(
                "DELETE FROM dbo.SecureNowAnalysisRecoveryJobs WHERE TenantId = @TenantId AND SnapshotId = @SnapshotId;",
                new { scope.TenantId, SnapshotId = snapshot });

            SecureNowAnalysisRecoveryJob repaired = Assert.Single(
                await jobs.ReconcileInventoryAdmissionsAsync(tenant, admission, CancellationToken.None));

            Assert.Equal(snapshot, repaired.SnapshotId);
        }
        finally
        {
            await seed.ExecuteAsync("""
                DELETE FROM dbo.InventoryChangeDeliveryCheckpointApplied WHERE TenantId = @tenant;
                DELETE FROM dbo.SecureNowAnalysisRecoveryJobs WHERE TenantId = @tenant;
                DELETE FROM dbo.AzureInventoryResources WHERE TenantId = @tenant;
                DELETE FROM dbo.AzureInventorySnapshots WHERE TenantId = @tenant;
                DELETE FROM dbo.AzureExtractorPackages WHERE TenantId = @tenant;
                DELETE FROM dbo.Projects WHERE TenantId = @tenant;
                DELETE FROM dbo.TenantWorkspaces WHERE TenantId = @tenant;
                DELETE FROM dbo.Tenants WHERE Id = @tenant;
                """, new { tenant });
        }
    }

    [SkippableFact]
    public async Task Later_complete_capture_drops_resources_missing_from_authoritative_inventory()
    {
        Skip.IfNot(fixture.IsSqlServerAvailable, SqlServerPersistenceFixture.SqlServerUnavailableSkipReason);

        await using SqlConnection seed = new(fixture.ConnectionString);
        await seed.OpenAsync();
        ScopeContext scope = new() { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() };
        string subscription = Guid.NewGuid().ToString("D");
        SqlConnectionFactory factory = new(fixture.ConnectionString);
        SqlAzureInventorySnapshotRepository snapshots = new(factory);
        var admission = new SecureNowAnalysisRecoveryAdmission(new string('D', 64), false, 120);

        try
        {
            await SeedProjectAsync(seed, scope.TenantId, scope.WorkspaceId, scope.ProjectId);
            DateTime baseline = new(2025, 1, 4, 0, 0, 0, DateTimeKind.Utc);
            Guid withRetired = await SeedSnapshotAsync(seed, scope.TenantId, scope.WorkspaceId, scope.ProjectId,
                subscription, baseline.AddMinutes(-5));
            Guid current = await SeedSnapshotAsync(seed, scope.TenantId, scope.WorkspaceId, scope.ProjectId,
                subscription, baseline);
            string[] both = ["shared-vault", "retired-gateway"];
            string[] currentOnly = ["shared-vault"];

            await MaterializeHelper(snapshots, scope, subscription, withRetired, both, null);
            await MaterializeHelper(snapshots, scope, subscription, current, currentOnly, admission);

            SqlSecureNowAnalysisRecoveryJobs jobs = new(factory, new FixedPersistenceScopeContextProvider(scope));
            SecureNowAnalysisRecoveryJob job = Assert.Single(
                await jobs.ReconcileInventoryAdmissionsAsync(scope.TenantId, admission, CancellationToken.None));

            Assert.Equal(current, job.SnapshotId);

            IReadOnlyList<AzureInventoryResourceRecord>? rows =
                await snapshots.ListResourcesBySnapshotIdAsync(scope, current);
            Assert.NotNull(rows);
            string[] identities = rows.Select(row => row.AzureResourceId).Order(StringComparer.Ordinal).ToArray();
            Assert.DoesNotContain(identities, id => id.EndsWith("/retired-gateway", StringComparison.Ordinal));
            Assert.Contains(identities, id => id.EndsWith("/shared-vault", StringComparison.Ordinal));
        }
        finally
        {
            Guid tenant = scope.TenantId;
            await seed.ExecuteAsync("""
                DELETE FROM dbo.InventoryChangeDeliveryCheckpointApplied WHERE TenantId = @tenant;
                DELETE FROM dbo.SecureNowAnalysisRecoveryJobs WHERE TenantId = @tenant;
                DELETE FROM dbo.AzureInventoryResources WHERE TenantId = @tenant;
                DELETE FROM dbo.AzureInventorySnapshots WHERE TenantId = @tenant;
                DELETE FROM dbo.AzureExtractorPackages WHERE TenantId = @tenant;
                DELETE FROM dbo.Projects WHERE TenantId = @tenant;
                DELETE FROM dbo.TenantWorkspaces WHERE TenantId = @tenant;
                DELETE FROM dbo.Tenants WHERE Id = @tenant;
                """, new { tenant });
        }
    }

    [SkippableFact]
    public async Task Checkpoint_repair_does_not_admit_partial_snapshots_even_when_checkpoint_row_exists()
    {
        Skip.IfNot(fixture.IsSqlServerAvailable, SqlServerPersistenceFixture.SqlServerUnavailableSkipReason);

        await using SqlConnection seed = new(fixture.ConnectionString);
        await seed.OpenAsync();
        Guid tenant = Guid.NewGuid();
        ScopeContext scope = new() { TenantId = tenant, WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() };
        string subscription = Guid.NewGuid().ToString("D");
        var admission = new SecureNowAnalysisRecoveryAdmission(new string('D', 64), false, 120);
        SqlConnectionFactory factory = new(fixture.ConnectionString);
        var jobs = new SqlSecureNowAnalysisRecoveryJobs(factory, new FixedPersistenceScopeContextProvider(scope));

        try
        {
            await SeedProjectAsync(seed, tenant, scope.WorkspaceId, scope.ProjectId);
            Guid snapshot = await SeedSnapshotAsync(seed, tenant, scope.WorkspaceId, scope.ProjectId, subscription,
                new DateTime(2025, 1, 5, 0, 0, 0, DateTimeKind.Utc), partial: true);

            await InsertCheckpointRowAsync(seed, scope, subscription, ordinal: 1, snapshot.ToString("D"));

            Assert.Empty(await jobs.ReconcileInventoryAdmissionsAsync(tenant, admission, CancellationToken.None));
            Assert.Equal(0, await seed.ExecuteScalarAsync<int>(
                "SELECT COUNT(*) FROM dbo.SecureNowAnalysisRecoveryJobs WHERE TenantId = @tenant;", new { tenant }));
        }
        finally
        {
            await seed.ExecuteAsync("""
                DELETE FROM dbo.InventoryChangeDeliveryCheckpointApplied WHERE TenantId = @tenant;
                DELETE FROM dbo.SecureNowAnalysisRecoveryJobs WHERE TenantId = @tenant;
                DELETE FROM dbo.AzureInventorySnapshots WHERE TenantId = @tenant;
                DELETE FROM dbo.AzureExtractorPackages WHERE TenantId = @tenant;
                DELETE FROM dbo.Projects WHERE TenantId = @tenant;
                DELETE FROM dbo.TenantWorkspaces WHERE TenantId = @tenant;
                DELETE FROM dbo.Tenants WHERE Id = @tenant;
                """, new { tenant });
        }
    }

    [SkippableFact]
    public async Task Repair_sweep_admits_at_most_four_missing_jobs_per_pass()
    {
        Skip.IfNot(fixture.IsSqlServerAvailable, SqlServerPersistenceFixture.SqlServerUnavailableSkipReason);

        await using SqlConnection seed = new(fixture.ConnectionString);
        await seed.OpenAsync();
        Guid tenant = Guid.NewGuid();
        ScopeContext scope = new() { TenantId = tenant, WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() };
        DateTime captured = new(2025, 1, 7, 0, 0, 0, DateTimeKind.Utc);
        var admission = new SecureNowAnalysisRecoveryAdmission(new string('F', 64), false, 120);
        SqlConnectionFactory factory = new(fixture.ConnectionString);
        var jobs = new SqlSecureNowAnalysisRecoveryJobs(factory, new FixedPersistenceScopeContextProvider(scope));

        try
        {
            await SeedProjectAsync(seed, tenant, scope.WorkspaceId, scope.ProjectId);

            for (int index = 0; index < 5; index++)
            {
                string subscription = Guid.NewGuid().ToString("D");
                await SeedSnapshotAsync(seed, tenant, scope.WorkspaceId, scope.ProjectId, subscription,
                    captured.AddMinutes(index));
            }

            IReadOnlyList<SecureNowAnalysisRecoveryJob> first =
                await jobs.ReconcileInventoryAdmissionsAsync(tenant, admission, CancellationToken.None);

            Assert.Equal(4, first.Count);
            Assert.Equal(4, await seed.ExecuteScalarAsync<int>(
                "SELECT COUNT(*) FROM dbo.SecureNowAnalysisRecoveryJobs WHERE TenantId = @tenant;", new { tenant }));

            IReadOnlyList<SecureNowAnalysisRecoveryJob> second =
                await jobs.ReconcileInventoryAdmissionsAsync(tenant, admission, CancellationToken.None);

            SecureNowAnalysisRecoveryJob remainder = Assert.Single(second);
            Assert.Equal(5, await seed.ExecuteScalarAsync<int>(
                "SELECT COUNT(*) FROM dbo.SecureNowAnalysisRecoveryJobs WHERE TenantId = @tenant;", new { tenant }));
            Assert.DoesNotContain(first, job => job.SnapshotId == remainder.SnapshotId);
        }
        finally
        {
            await seed.ExecuteAsync("""
                DELETE FROM dbo.SecureNowAnalysisRecoveryJobs WHERE TenantId = @tenant;
                DELETE FROM dbo.AzureInventorySnapshots WHERE TenantId = @tenant;
                DELETE FROM dbo.AzureExtractorPackages WHERE TenantId = @tenant;
                DELETE FROM dbo.Projects WHERE TenantId = @tenant;
                DELETE FROM dbo.TenantWorkspaces WHERE TenantId = @tenant;
                DELETE FROM dbo.Tenants WHERE Id = @tenant;
                """, new { tenant });
        }
    }

    [SkippableFact]
    public async Task Many_missed_deletes_converge_on_the_latest_complete_capture()
    {
        Skip.IfNot(fixture.IsSqlServerAvailable, SqlServerPersistenceFixture.SqlServerUnavailableSkipReason);

        await using SqlConnection seed = new(fixture.ConnectionString);
        await seed.OpenAsync();
        ScopeContext scope = new() { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() };
        string subscription = Guid.NewGuid().ToString("D");
        DateTime baseline = new(2025, 1, 8, 0, 0, 0, DateTimeKind.Utc);
        SqlConnectionFactory factory = new(fixture.ConnectionString);
        SqlAzureInventorySnapshotRepository snapshots = new(factory);
        var admission = new SecureNowAnalysisRecoveryAdmission(new string('G', 64), false, 120);

        try
        {
            await SeedProjectAsync(seed, scope.TenantId, scope.WorkspaceId, scope.ProjectId);
            string[] retired = Enumerable.Range(0, 25).Select(index => $"retired-{index:D2}").ToArray();
            string[] surviving = Enumerable.Range(0, 5).Select(index => $"active-{index:D2}").ToArray();
            string[] prior = retired.Concat(surviving).ToArray();

            Guid stale = await SeedSnapshotAsync(seed, scope.TenantId, scope.WorkspaceId, scope.ProjectId, subscription,
                baseline.AddMinutes(-10));
            Guid current = await SeedSnapshotAsync(seed, scope.TenantId, scope.WorkspaceId, scope.ProjectId, subscription,
                baseline);

            await MaterializeHelper(snapshots, scope, subscription, stale, prior, null);
            await MaterializeHelper(snapshots, scope, subscription, current, surviving, admission);

            SqlSecureNowAnalysisRecoveryJobs repair = new(factory, new FixedPersistenceScopeContextProvider(scope));
            SecureNowAnalysisRecoveryJob job = Assert.Single(
                await repair.ReconcileInventoryAdmissionsAsync(scope.TenantId, admission, CancellationToken.None));

            Assert.Equal(current, job.SnapshotId);

            IReadOnlyList<AzureInventoryResourceRecord>? rows =
                await snapshots.ListResourcesBySnapshotIdAsync(scope, current);
            Assert.NotNull(rows);
            Assert.Equal(5, rows.Count);
            Assert.All(rows, row => Assert.Contains("/active-", row.AzureResourceId, StringComparison.Ordinal));
        }
        finally
        {
            Guid tenant = scope.TenantId;
            await seed.ExecuteAsync("""
                DELETE FROM dbo.InventoryChangeDeliveryCheckpointApplied WHERE TenantId = @tenant;
                DELETE FROM dbo.SecureNowAnalysisRecoveryJobs WHERE TenantId = @tenant;
                DELETE FROM dbo.AzureInventoryResources WHERE TenantId = @tenant;
                DELETE FROM dbo.AzureInventorySnapshots WHERE TenantId = @tenant;
                DELETE FROM dbo.AzureExtractorPackages WHERE TenantId = @tenant;
                DELETE FROM dbo.Projects WHERE TenantId = @tenant;
                DELETE FROM dbo.TenantWorkspaces WHERE TenantId = @tenant;
                DELETE FROM dbo.Tenants WHERE Id = @tenant;
                """, new { tenant });
        }
    }

    [SkippableFact]
    public async Task Orphan_delivery_checkpoint_rows_do_not_admit_without_matching_complete_snapshot()
    {
        Skip.IfNot(fixture.IsSqlServerAvailable, SqlServerPersistenceFixture.SqlServerUnavailableSkipReason);

        await using SqlConnection seed = new(fixture.ConnectionString);
        await seed.OpenAsync();
        Guid tenant = Guid.NewGuid();
        ScopeContext scope = new() { TenantId = tenant, WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() };
        string subscription = Guid.NewGuid().ToString("D");
        var admission = new SecureNowAnalysisRecoveryAdmission(new string('E', 64), false, 120);
        SqlConnectionFactory factory = new(fixture.ConnectionString);
        var jobs = new SqlSecureNowAnalysisRecoveryJobs(factory, new FixedPersistenceScopeContextProvider(scope));

        try
        {
            await SeedProjectAsync(seed, tenant, scope.WorkspaceId, scope.ProjectId);
            string missingSnapshot = Guid.NewGuid().ToString("D");
            await InsertCheckpointRowAsync(seed, scope, subscription, ordinal: 1, missingSnapshot);

            Assert.Empty(await jobs.ReconcileInventoryAdmissionsAsync(tenant, admission, CancellationToken.None));
        }
        finally
        {
            await seed.ExecuteAsync("""
                DELETE FROM dbo.InventoryChangeDeliveryCheckpointApplied WHERE TenantId = @tenant;
                DELETE FROM dbo.SecureNowAnalysisRecoveryJobs WHERE TenantId = @tenant;
                DELETE FROM dbo.AzureInventorySnapshots WHERE TenantId = @tenant;
                DELETE FROM dbo.AzureExtractorPackages WHERE TenantId = @tenant;
                DELETE FROM dbo.Projects WHERE TenantId = @tenant;
                DELETE FROM dbo.TenantWorkspaces WHERE TenantId = @tenant;
                DELETE FROM dbo.Tenants WHERE Id = @tenant;
                """, new { tenant });
        }
    }

    private static async Task MaterializeHelper(
        SqlAzureInventorySnapshotRepository repository,
        ScopeContext owner,
        string subscriptionId,
        Guid snapshot,
        string[] names,
        SecureNowAnalysisRecoveryAdmission? delivery)
    {
        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(string.Join("\n", names.Order(StringComparer.Ordinal))));
        InventoryChangeDeliveryCheckpointWrite? checkpoint = delivery is null
            ? null
            : InventoryChangeDeliveryObservationFactory.ForMaterializedCapture(
                snapshot, hash, AzureInventoryCaptureStatus.Succeeded, subscriptionId, names.Length);

        await repository.MaterializeSnapshotAsync(owner, snapshot, new AzureInventorySnapshotMaterializeWriteRequest
        {
            AnalysisRecovery = delivery,
            DeliveryCheckpoint = checkpoint,
            CaptureStatus = AzureInventoryCaptureStatus.Succeeded,
            CompletenessScore = 1m,
            ResourceCount = names.Length,
            ContentHashSha256 = hash,
            SubscriptionId = subscriptionId,
            Resources = names.Select(name => new AzureInventoryResourceRecord
            {
                ResourceRowId = Guid.NewGuid(),
                SnapshotId = snapshot,
                TenantId = owner.TenantId,
                CloudResourceId = Guid.NewGuid(),
                AzureResourceId =
                    $"/subscriptions/{subscriptionId}/resourceGroups/fnd124/providers/Microsoft.Network/privateEndpoints/{name}",
                ResourceType = "Microsoft.Network/privateEndpoints",
                SubscriptionId = subscriptionId,
            }).ToArray(),
        });
    }

    private static Task InsertCheckpointRowAsync(
        SqlConnection db,
        ScopeContext scope,
        string subscriptionId,
        int ordinal,
        string observationId) =>
        db.ExecuteAsync("""
            INSERT dbo.InventoryChangeDeliveryCheckpointApplied
                (TenantId, WorkspaceId, ProjectId, SubscriptionId, Ordinal, ObservationId, Payload)
            VALUES (@TenantId, @WorkspaceId, @ProjectId, @SubscriptionId, @Ordinal, @ObservationId, N'{}');
            """, new
        {
            scope.TenantId,
            scope.WorkspaceId,
            scope.ProjectId,
            SubscriptionId = subscriptionId,
            Ordinal = ordinal,
            ObservationId = observationId,
        });

    private static Task<int> SeedProjectAsync(SqlConnection db, Guid tenant, Guid workspace, Guid project) =>
        db.ExecuteAsync("""
            INSERT dbo.Tenants (Id, Name, Slug, Tier, EntraTenantId)
              VALUES (@tenant, N'FND-124 test tenant', @slug, N'Standard', NULL);
            INSERT dbo.TenantWorkspaces (Id, TenantId, Name, DefaultProjectId)
              VALUES (@workspace, @tenant, N'FND-124 test workspace', @project);
            INSERT dbo.Projects (Id, TenantId, WorkspaceId, Name, IsDeleted)
              VALUES (@project, @tenant, @workspace, N'FND-124 test project', 0);
            """, new { tenant, workspace, project, slug = "fnd124-" + tenant.ToString("N") });

    private static async Task<Guid> SeedSnapshotAsync(SqlConnection db, Guid tenant, Guid workspace, Guid project,
        string subscription, DateTime captured, bool partial = false)
    {
        Guid snapshot = Guid.NewGuid(), package = Guid.NewGuid();
        await db.ExecuteAsync("""
            INSERT dbo.AzureExtractorPackages (PackageId, TenantId, WorkspaceId, ProjectId, CreatedUtc,
                 SchemaVersion, OriginalFileName, ManifestJson, PackageBytes)
              VALUES (@package, @tenant, @workspace, @project, SYSUTCDATETIME(), 1, N'test.zip', N'{}', 0x504B);
            INSERT dbo.AzureInventorySnapshots
                (SnapshotId, TenantId, WorkspaceId, ProjectId, PackageId, SubscriptionId, CapturedUtc,
                 CaptureStatus, ResourceCount, CompletenessScore, ContentHashSha256, CreatedUtc, UpdatedUtc)
              VALUES (@snapshot, @tenant, @workspace, @project, @package, @subscription, @captured,
                      @status, 1, @completeness, @hash, SYSUTCDATETIME(), SYSUTCDATETIME());
            """, new
            {
                snapshot, tenant, workspace, project, package, subscription, captured,
                status = (int)(partial ? AzureInventoryCaptureStatus.Partial : AzureInventoryCaptureStatus.Succeeded),
                completeness = partial ? 0m : 1m,
                hash = new byte[32],
            });
        return snapshot;
    }
}

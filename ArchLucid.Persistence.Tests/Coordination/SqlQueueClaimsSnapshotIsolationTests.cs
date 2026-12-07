using ArchLucid.Core.Scoping;
using ArchLucid.Core.Tenancy;
using ArchLucid.Persistence.Connections;
using ArchLucid.Persistence.Coordination.Export;
using ArchLucid.Persistence.Coordination.Projection;
using ArchLucid.Persistence.Cosmos;
using ArchLucid.Persistence.Data.Infrastructure;
using ArchLucid.Persistence.Tenancy;
using ArchLucid.TestSupport;

using Dapper;

using Microsoft.Data.SqlClient;

namespace ArchLucid.Persistence.Tests.Coordination;

[Collection(nameof(SqlServerPersistenceCollection))]
[Trait("Category", "SqlServerContainer")]
public sealed class SqlQueueClaimsSnapshotIsolationTests(SqlServerPersistenceFixture fixture)
{
    [SkippableTheory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Authority_pipeline_claim_does_not_return_or_lease_foreign_payloads(bool startInSerializable)
    {
        Skip.IfNot(fixture.IsSqlServerAvailable, SqlServerPersistenceFixture.SqlServerUnavailableSkipReason);

        SqlConnectionFactory factory = new(fixture.ConnectionString);
        DapperAuthorityPipelineWorkRepository repository = new(factory);
        await using SqlConnection connection = await factory.CreateOpenConnectionAsync(CancellationToken.None);
        (await connection.ExecuteScalarAsync<bool>(
            "SELECT is_read_committed_snapshot_on FROM sys.databases WHERE database_id = DB_ID();")).Should().BeTrue();
        Guid tenant = Guid.NewGuid(), workspace = Guid.NewGuid(), project = Guid.NewGuid(), localRun = Guid.NewGuid();
        Guid[] foreignRuns = [Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()];
        Guid[] allRuns = [localRun, .. foreignRuns];
        Guid foreignTenant = Guid.NewGuid(), foreignWorkspace = Guid.NewGuid(), foreignProject = Guid.NewGuid();

        try
        {
            // The outbox has a real FK to the persisted review; seed all four distinct scopes.
            await connection.ExecuteAsync("""
                INSERT INTO dbo.Runs (RunId, TenantId, WorkspaceId, ScopeProjectId, ProjectId, CreatedUtc)
                VALUES (@localRun, @tenant, @workspace, @project, N'fixture', SYSUTCDATETIME()),
                       (@foreignRun0, @foreignTenant, @workspace, @project, N'fixture', SYSUTCDATETIME()),
                       (@foreignRun1, @tenant, @foreignWorkspace, @project, N'fixture', SYSUTCDATETIME()),
                       (@foreignRun2, @tenant, @workspace, @foreignProject, N'fixture', SYSUTCDATETIME());
                """, new { localRun, tenant, workspace, project, foreignTenant, foreignWorkspace, foreignProject,
                    foreignRun0 = foreignRuns[0], foreignRun1 = foreignRuns[1], foreignRun2 = foreignRuns[2] });
            await repository.EnqueueAsync(localRun, tenant, workspace, project, "{}");
            await repository.EnqueueAsync(foreignRuns[0], foreignTenant, workspace, project, "{}");
            await repository.EnqueueAsync(foreignRuns[1], tenant, foreignWorkspace, project, "{}");
            await repository.EnqueueAsync(foreignRuns[2], tenant, workspace, foreignProject, "{}");

            using IDisposable drain = AmbientScopeContext.Push(new ScopeContext
            {
                TenantId = tenant, WorkspaceId = workspace, ProjectId = project,
            });
            (await repository.CountActionablePendingAsync()).Should().Be(1);
            ISqlConnectionFactory claimFactory = factory;
            if (startInSerializable)
            {
                SqlConnectionStringBuilder claimPool = new(fixture.ConnectionString)
                {
                    ApplicationName = "ArchLucid.Tests.SerializableAuthorityClaim",
                    MaxPoolSize = 1,
                };
                claimFactory = new SerializableSessionFactory(new SqlConnectionFactory(claimPool.ConnectionString));
            }

            DapperAuthorityPipelineWorkRepository claims = new(claimFactory);
            (await claims.DequeuePendingAsync(10, 60)).Should().ContainSingle().Which.RunId.Should().Be(localRun);
            (await claims.DequeuePendingAsync(10, 60)).Should().BeEmpty();
            (await repository.CountActionablePendingAsync()).Should().Be(0);

            int untouched = await connection.ExecuteScalarAsync<int>("""
                SELECT COUNT(*) FROM dbo.AuthorityPipelineWorkOutbox
                WHERE RunId IN @foreignRuns AND LockedUntilUtc IS NULL AND ProcessedUtc IS NULL AND AttemptCount = 0;
                """, new { foreignRuns });
            untouched.Should().Be(3);
        }
        finally
        {
            await connection.ExecuteAsync("DELETE FROM dbo.AuthorityPipelineWorkOutbox WHERE RunId IN @allRuns;", new { allRuns });
            await connection.ExecuteAsync("DELETE FROM dbo.Runs WHERE RunId IN @allRuns;", new { allRuns });
        }
    }

    [SkippableTheory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Blob_export_claim_preserves_new_requester_binding_and_skips_legacy_rows(bool startInSerializable)
    {
        Skip.IfNot(fixture.IsSqlServerAvailable, SqlServerPersistenceFixture.SqlServerUnavailableSkipReason);

        CancellationToken ct = CancellationToken.None;
        SqlConnectionFactory factory = new(fixture.ConnectionString);
        DapperRunExportBlobPushOutboxRepository repository = new(factory);
        await using SqlConnection connection = await factory.CreateOpenConnectionAsync(ct);
        Guid legacyId = Guid.NewGuid();
        Guid legacyRun = Guid.NewGuid();
        Guid newRun = Guid.NewGuid();
        Guid tenant = Guid.NewGuid();
        Guid workspace = Guid.NewGuid();
        Guid project = Guid.NewGuid();
        Guid requesterId = Guid.NewGuid();
        string actorKey = $"jwt:{Guid.NewGuid():D}";
        const string destination = "https://acct.blob.core.windows.net/c/b?sas=fixture";

        try
        {
            await connection.ExecuteAsync("""
                INSERT INTO dbo.RunExportBlobPushOutbox
                    (OutboxId, RunId, TenantId, WorkspaceId, ProjectId, DestinationSasUrl, CreatedUtc)
                VALUES (@legacyId, @legacyRun, @tenant, @workspace, @project, @destination,
                        DATEADD(DAY, -1, SYSUTCDATETIME()));
                """, new { legacyId, legacyRun, tenant, workspace, project, destination });
            await repository.EnqueueAsync(newRun, tenant, workspace, project, destination, actorKey, requesterId, ct);

            ISqlConnectionFactory claimFactory = factory;
            if (startInSerializable)
            {
                SqlConnectionStringBuilder claimPool = new(fixture.ConnectionString)
                {
                    ApplicationName = "ArchLucid.Tests.SerializableBlobExportClaim",
                    MaxPoolSize = 1,
                };
                claimFactory = new SerializableSessionFactory(new SqlConnectionFactory(claimPool.ConnectionString));
            }

            DapperRunExportBlobPushOutboxRepository claimRepository = new(claimFactory);
            IReadOnlyList<RunExportBlobPushOutboxEntry> claims = await claimRepository.DequeuePendingAsync(100, 60, ct);
            RunExportBlobPushOutboxEntry claim = claims.Should().ContainSingle(row => row.RunId == newRun).Subject;
            claim.RequestedByActorKey.Should().Be(actorKey);
            claim.RequestedByDirectoryUserId.Should().Be(requesterId);
            claims.Should().NotContain(row => row.RunId == legacyRun);
            (await claimRepository.DequeuePendingAsync(100, 60, ct))
                .Should().NotContain(row => row.RunId == newRun || row.RunId == legacyRun);
            bool legacyUnchanged = await connection.ExecuteScalarAsync<bool>("""
                SELECT CONVERT(bit, CASE WHEN LockedUntilUtc IS NULL AND ProcessedUtc IS NULL
                    AND DeadLetteredUtc IS NULL AND AttemptCount = 0 THEN 1 ELSE 0 END)
                FROM dbo.RunExportBlobPushOutbox WHERE OutboxId = @legacyId;
                """, new { legacyId });
            legacyUnchanged.Should().BeTrue();
        }
        finally
        {
            await connection.ExecuteAsync(
                "DELETE FROM dbo.RunExportBlobPushOutbox WHERE OutboxId = @legacyId OR RunId = @newRun;",
                new { legacyId, newRun });
        }
    }

    [SkippableFact]
    public async Task Warm_standby_claims_oldest_catalog_once_even_from_serializable_session()
    {
        Skip.IfNot(fixture.IsSqlServerAvailable, SqlServerPersistenceFixture.SqlServerUnavailableSkipReason);

        CancellationToken ct = CancellationToken.None;
        string connectionString = new SqlConnectionStringBuilder(fixture.ConnectionString)
        {
            InitialCatalog = "ArchLucidStandbyClaim_" + Guid.NewGuid().ToString("N"),
        }.ConnectionString;

        await SqlServerTestCatalogCommands.EnsureCatalogExistsAsync(connectionString, ct);
        try
        {
            DatabaseMigrator.RunSystem(connectionString);
            DedicatedSystemSqlConnectionFactory factory = new(connectionString);
            DapperWarmTenantCatalogStandbyRepository seed = new(factory);
            DapperWarmTenantCatalogStandbyRepository claims = new(new SerializableSystemSessionFactory(factory));
            await using (SqlConnection connection = await factory.CreateOpenConnectionAsync(ct))
            {
                (await connection.ExecuteScalarAsync<bool>(
                    "SELECT is_read_committed_snapshot_on FROM sys.databases WHERE database_id = DB_ID();")).Should().BeTrue();
            }

            DateTimeOffset ready = new(2026, 12, 5, 0, 0, 0, TimeSpan.Zero);
            Guid older = Guid.NewGuid(), newer = Guid.NewGuid();
            await seed.InsertStandbyAsync(new WarmTenantCatalogStandbyRecord
            {
                StandbyId = newer, SqlLogicalDatabaseName = "fixture_newer", CreatedUtc = ready.AddMinutes(1), SchemaReadyUtc = ready,
            }, ct);
            await seed.InsertStandbyAsync(new WarmTenantCatalogStandbyRecord
            {
                StandbyId = older, SqlLogicalDatabaseName = "fixture_older", CreatedUtc = ready, SchemaReadyUtc = ready,
            }, ct);

            WarmTenantCatalogStandbyRecord first = Assert.IsType<WarmTenantCatalogStandbyRecord>(
                await claims.TryClaimOldestUnclaimedAsync(ct));
            first.StandbyId.Should().Be(older);
            first.ClaimedUtc.Should().NotBeNull();
            WarmTenantCatalogStandbyRecord second = Assert.IsType<WarmTenantCatalogStandbyRecord>(
                await claims.TryClaimOldestUnclaimedAsync(ct));
            second.StandbyId.Should().Be(newer);
            (await claims.TryClaimOldestUnclaimedAsync(ct)).Should().BeNull();
        }
        finally
        {
            SqlServerTestCatalogCommands.DropCatalogIfExists(connectionString);
        }
    }

    [SkippableFact]
    public async Task Queue_claims_execute_in_a_catalog_with_read_committed_snapshot_enabled()
    {
        Skip.IfNot(fixture.IsSqlServerAvailable, SqlServerPersistenceFixture.SqlServerUnavailableSkipReason);

        CancellationToken ct = CancellationToken.None;
        SqlConnectionFactory factory = new(fixture.ConnectionString);
        await using SqlConnection connection = await factory.CreateOpenConnectionAsync(ct);
        bool snapshotEnabled = await connection.ExecuteScalarAsync<bool>(
            "SELECT is_read_committed_snapshot_on FROM sys.databases WHERE database_id = DB_ID();");
        snapshotEnabled.Should().BeTrue();

        await new DapperAuthorityPipelineWorkRepository(factory).DequeuePendingAsync(1, 60, ct);
        await new DapperRunExportBlobPushOutboxRepository(factory).DequeuePendingAsync(1, 60, ct);
        await new DapperPostCommitProjectionOutboxRepository(factory).DequeuePendingAsync(1, 60, ct);
        await new DapperRetrievalIndexingOutboxRepository(factory).DequeuePendingAsync(1, 60, ct);
        await new DapperCosmosGraphSnapshotOutboxRepository(factory).DequeuePendingAsync(1, 60, ct);

        int? standbyTableId = await connection.ExecuteScalarAsync<int?>(
            "SELECT OBJECT_ID(N'dbo.WarmTenantCatalogStandby', N'U');");
        standbyTableId.Should().NotBeNull();
        DedicatedSystemSqlConnectionFactory systemFactory = new(fixture.ConnectionString);
        await new DapperWarmTenantCatalogStandbyRepository(systemFactory).TryClaimOldestUnclaimedAsync(ct);
    }

    // Force the initial SQL session state so this catches the contract violation even on drivers
    // that reset transaction isolation when a pooled connection is checked out.
    private sealed class SerializableSessionFactory(ISqlConnectionFactory inner) : ISqlConnectionFactory
    {
        public Task<SqlConnection> CreateOpenConnectionAsync(CancellationToken ct) => OpenSerializableAsync(inner.CreateOpenConnectionAsync, ct);
    }

    private sealed class SerializableSystemSessionFactory(ISystemSqlConnectionFactory inner) : ISystemSqlConnectionFactory
    {
        public string SystemConnectionString => inner.SystemConnectionString;

        public Task<SqlConnection> CreateOpenConnectionAsync(CancellationToken ct) => OpenSerializableAsync(inner.CreateOpenConnectionAsync, ct);
    }

    private static async Task<SqlConnection> OpenSerializableAsync(
        Func<CancellationToken, Task<SqlConnection>> open, CancellationToken ct)
    {
        SqlConnection connection = await open(ct);
        try
        {
            await connection.ExecuteAsync(new CommandDefinition(
                "SET TRANSACTION ISOLATION LEVEL SERIALIZABLE;", cancellationToken: ct));
            Assert.Equal(4, await connection.ExecuteScalarAsync<int>(new CommandDefinition(
                "SELECT transaction_isolation_level FROM sys.dm_exec_sessions WHERE session_id = @@SPID;",
                cancellationToken: ct)));
            return connection;
        }
        catch
        {
            await connection.DisposeAsync();
            throw;
        }
    }
}

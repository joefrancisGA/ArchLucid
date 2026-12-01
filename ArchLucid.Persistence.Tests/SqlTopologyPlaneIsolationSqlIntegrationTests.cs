using ArchLucid.Core.Configuration;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Tenancy;

using ArchLucid.Persistence.Connections;
using ArchLucid.Persistence.Data.Infrastructure;
using ArchLucid.Persistence.Tenancy;

using ArchLucid.TestSupport;

using Dapper;

using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using Moq;

namespace ArchLucid.Persistence.Tests;

/// <summary>
///     Validates system vs tenant DbUp planes and <see cref="ScopedRoutingSqlConnectionFactory" /> routing against real SQL.
/// </summary>
[Trait("Category", "SqlServerContainer")]
[Trait("Category", "SqlServerTenantTopology")]
public sealed class SqlTopologyPlaneIsolationSqlIntegrationTests
{
    [SkippableFact]
    public async Task System_migrations_exclude_product_tables_tenant_migrations_exclude_control_plane_bindings_table()
    {
        PreparedTopologyDatabases d = PrepareTopologyDatabasesOrSkip();

        await TableShouldExistAsync(d.SystemCatalogConnectionString, "TenantDatabaseBindings", expected: true);
        // Tenant baseline + DbUp define dbo.Reviews (ADR 0064); dbo.Runs is a synonym after migration 295.
        await TableShouldExistAsync(d.SystemCatalogConnectionString, "Reviews", expected: false);
        await TableShouldExistAsync(d.SystemCatalogConnectionString, "Runs", expected: false);

        await TableShouldExistAsync(d.TenantCatalogConnectionString, "Reviews", expected: true);
        await TableShouldExistAsync(d.TenantCatalogConnectionString, "TenantDatabaseBindings", expected: false);
    }

    [SkippableFact]
    public async Task Scoped_routing_opens_system_catalog_without_tenant_scope_and_bound_tenant_catalog_when_scoped()
    {
        PreparedTopologyDatabases d = PrepareTopologyDatabasesOrSkip();

        SqlConnectionStringBuilder tenantBuilder = new(d.TenantCatalogConnectionString);
        string logicalDbName = tenantBuilder.InitialCatalog;

        await SeedSystemTenantAndBindingAsync(
            d.SystemCatalogConnectionString,
            d.TenantId,
            logicalDbName);

        SqlTopologyOptions topology = new()
        {
            Mode = SqlTopologyMode.SystemWithPerTenantCatalogs,
            TenantCatalogConnectionStringTemplate = BuildMasterTemplateConnectionString(tenantBuilder),
            TenantBindingCacheSeconds = 30,
        };

        IOptionsMonitor<SqlTopologyOptions> topologyMonitor = new StubOptionsMonitor(topology);
        ISystemSqlConnectionFactory systemFactory =
            new DedicatedSystemSqlConnectionFactory(d.SystemCatalogConnectionString);
        ITenantDatabaseBindingRepository bindings = new DapperTenantDatabaseBindingRepository(systemFactory);
        IMemoryCache cache = new MemoryCache(new MemoryCacheOptions());
        IOptionsMonitor<ArchLucidPersistenceOptions> persistence =
            new StubPersistenceOptionsMonitor(new ArchLucidPersistenceOptions
            {
                ReadOnlyConnectionStringTemplate = BuildMasterTemplateConnectionString(tenantBuilder),
            });
        TenantDatabaseResolver resolver =
            new(bindings, cache, topologyMonitor, persistence, d.SystemCatalogConnectionString);

        ScopedRoutingSqlConnectionFactory routingWithTenant = new(
            d.SystemCatalogConnectionString,
            systemFactory,
            resolver,
            new FixedScopeContextProvider(d.TenantId),
            topologyMonitor);

        await using (SqlConnection tenantConn = await routingWithTenant.CreateOpenConnectionAsync(CancellationToken.None))
        {
            tenantConn.Database.Should().Be(logicalDbName);
        }

        ReadOnlyDbConnectionFactory readOnly = new(
            routingWithTenant, systemFactory, resolver, new FixedScopeContextProvider(d.TenantId),
            persistence, topologyMonitor, Microsoft.Extensions.Options.Options.Create(new SqlOpenResilienceOptions()),
            NullLogger<ReadOnlyDbConnectionFactory>.Instance);
        await using (SqlConnection readOnlyConn = await readOnly.CreateOpenConnectionAsync(CancellationToken.None))
        {
            readOnlyConn.Database.Should().Be(logicalDbName);
        }

        ScopedRoutingSqlConnectionFactory routingSystem = new(
            d.SystemCatalogConnectionString,
            systemFactory,
            resolver,
            new FixedScopeContextProvider(Guid.Empty),
            topologyMonitor);

        SqlConnectionStringBuilder systemBuilder = new(d.SystemCatalogConnectionString);
        await using (SqlConnection systemConn = await routingSystem.CreateOpenConnectionAsync(CancellationToken.None))
        {
            systemConn.Database.Should().Be(systemBuilder.InitialCatalog);
        }
    }

    [SkippableFact]
    public async Task Tenant_scoped_connection_is_isolated_from_other_tenant_catalog_project_rows()
    {
        await AssertTenantAScopedConnectionCannotSeeTenantBExclusiveProjectAsync();
    }

    /// <summary>
    ///     Security boundary regression: in multi-catalog topology, a connection opened under Tenant A must not read rows
    ///     that exist only in Tenant B&apos;s catalog. Runs only in CI/CD so local workflows are not blocked when SQL is absent.
    /// </summary>
    [SkippableFact]
    [Trait("Category", "CiPipelineOnly")]
    public async Task Tenant_A_connection_cannot_query_Tenant_B_catalog_rows_in_ci_pipeline_only()
    {
        Skip.IfNot(
            IsCiCdPipelineEnvironment(),
            "This boundary test runs in CI/CD (CI=true, GITHUB_ACTIONS, or TF_BUILD).");

        await AssertTenantAScopedConnectionCannotSeeTenantBExclusiveProjectAsync();
    }

    private static bool IsCiCdPipelineEnvironment()
    {
        static bool IsTruthy(string? value) =>
            string.Equals(value, "true", StringComparison.OrdinalIgnoreCase)
            || string.Equals(value, "1", StringComparison.OrdinalIgnoreCase);

        if (IsTruthy(Environment.GetEnvironmentVariable("CI")))
            return true;

        if (IsTruthy(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")))
            return true;

        if (string.Equals(Environment.GetEnvironmentVariable("TF_BUILD"), "True", StringComparison.Ordinal))
            return true;

        return false;
    }

    private static async Task AssertTenantAScopedConnectionCannotSeeTenantBExclusiveProjectAsync()
    {
        Guid tenantIdA = Guid.NewGuid();
        Guid tenantIdB = Guid.NewGuid();

        string sysName = "ArchLucidTopoSysIso" + Guid.NewGuid().ToString("N");
        string tntAName = "ArchLucidTopoTntA" + Guid.NewGuid().ToString("N");
        string tntBName = "ArchLucidTopoTntB" + Guid.NewGuid().ToString("N");

        string systemCatalogConnectionString;
        string tenantACatalogConnectionString;
        string tenantBCatalogConnectionString;

        try
        {
            systemCatalogConnectionString =
                SqlServerIntegrationTestConnections.CreateEphemeralApiDatabaseConnectionString(sysName);
            tenantACatalogConnectionString =
                SqlServerIntegrationTestConnections.CreateEphemeralApiDatabaseConnectionString(tntAName);
            tenantBCatalogConnectionString =
                SqlServerIntegrationTestConnections.CreateEphemeralApiDatabaseConnectionString(tntBName);
        }
        catch (InvalidOperationException ex)
        {
            Skip.If(true, ex.Message);
            throw new InvalidOperationException("Unreachable: Skip.If should throw.", ex);
        }

        try
        {
            SqlServerTestCatalogCommands.EnsureCatalogExists(systemCatalogConnectionString);
            SqlServerTestCatalogCommands.EnsureCatalogExists(tenantACatalogConnectionString);
            SqlServerTestCatalogCommands.EnsureCatalogExists(tenantBCatalogConnectionString);
            DatabaseMigrator.RunSystem(systemCatalogConnectionString);
            DatabaseMigrator.RunTenant(tenantACatalogConnectionString);
            DatabaseMigrator.RunTenant(tenantBCatalogConnectionString);
        }
        catch (Exception ex)
        {
            Skip.If(true, SqlServerPersistenceFixture.SqlServerUnavailableSkipReason + " " + ex.Message);
            throw new InvalidOperationException("Unreachable: Skip.If should throw.", ex);
        }

        SqlConnectionStringBuilder tenantBBuilder = new(tenantBCatalogConnectionString);
        string logicalDbNameB = tenantBBuilder.InitialCatalog;

        await SeedSystemTenantAndBindingAsync(systemCatalogConnectionString, tenantIdB, logicalDbNameB);

        Guid workspaceB = Guid.NewGuid();
        Guid defaultProjectB = Guid.NewGuid();
        Guid markerProjectId = Guid.NewGuid();

        await using (SqlConnection seedB = new(tenantBCatalogConnectionString))
        {
            await seedB.OpenAsync(CancellationToken.None);
            await seedB.ExecuteAsync(
                """
                IF NOT EXISTS (SELECT 1 FROM dbo.Tenants WHERE Id = @Tid)
                    INSERT INTO dbo.Tenants (Id, Name, Slug, Tier, EntraTenantId)
                    VALUES (@Tid, N'Tenant B iso', N'iso-b', N'Standard', NULL);
                IF NOT EXISTS (SELECT 1 FROM dbo.TenantWorkspaces WHERE Id = @Wid)
                    INSERT INTO dbo.TenantWorkspaces (Id, TenantId, Name, DefaultProjectId)
                    VALUES (@Wid, @Tid, N'Workspace B', @DPid);
                IF NOT EXISTS (SELECT 1 FROM dbo.Projects WHERE Id = @DPid)
                    INSERT INTO dbo.Projects (Id, TenantId, WorkspaceId, Name, CreatedUtc, IsDeleted)
                    VALUES (@DPid, @Tid, @Wid, N'default', SYSUTCDATETIME(), 0);
                IF NOT EXISTS (SELECT 1 FROM dbo.Projects WHERE Id = @Marker)
                    INSERT INTO dbo.Projects (Id, TenantId, WorkspaceId, Name, CreatedUtc, IsDeleted)
                    VALUES (@Marker, @Tid, @Wid, N'extra-b', SYSUTCDATETIME(), 0);
                """,
                new
                {
                    Tid = tenantIdB,
                    Wid = workspaceB,
                    DPid = defaultProjectB,
                    Marker = markerProjectId,
                });
        }

        SqlConnectionStringBuilder tenantABuilder = new(tenantACatalogConnectionString);
        string logicalDbNameA = tenantABuilder.InitialCatalog;

        await SeedSystemTenantAndBindingAsync(systemCatalogConnectionString, tenantIdA, logicalDbNameA);

        SqlTopologyOptions topology = new()
        {
            Mode = SqlTopologyMode.SystemWithPerTenantCatalogs,
            TenantCatalogConnectionStringTemplate = BuildMasterTemplateConnectionString(tenantABuilder),
            TenantBindingCacheSeconds = 30,
        };

        IOptionsMonitor<SqlTopologyOptions> topologyMonitor = new StubOptionsMonitor(topology);
        ISystemSqlConnectionFactory systemFactory =
            new DedicatedSystemSqlConnectionFactory(systemCatalogConnectionString);
        ITenantDatabaseBindingRepository bindings = new DapperTenantDatabaseBindingRepository(systemFactory);
        IMemoryCache cache = new MemoryCache(new MemoryCacheOptions());
        IOptionsMonitor<ArchLucidPersistenceOptions> persistence =
            new StubPersistenceOptionsMonitor(new ArchLucidPersistenceOptions());
        TenantDatabaseResolver resolver =
            new(bindings, cache, topologyMonitor, persistence, systemCatalogConnectionString);

        ScopedRoutingSqlConnectionFactory routingTenantA = new(
            systemCatalogConnectionString,
            systemFactory,
            resolver,
            new FixedScopeContextProvider(tenantIdA),
            topologyMonitor);

        await using (SqlConnection connA = await routingTenantA.CreateOpenConnectionAsync(CancellationToken.None))
        {
            int count = await connA.QuerySingleAsync<int>(
                "SELECT COUNT(1) FROM dbo.Projects WHERE Id = @Id;",
                new { Id = markerProjectId });

            count.Should().Be(0);
        }
    }

    [SkippableFact]
    public async Task Per_tenant_project_retention_preserves_other_tenant_and_default_projects()
    {
        PreparedTopologyDatabases d = PrepareTopologyDatabasesOrSkip();
        SqlConnectionStringBuilder tenantBuilder = new(d.TenantCatalogConnectionString);
        await SeedSystemTenantAndBindingAsync(d.SystemCatalogConnectionString, d.TenantId, tenantBuilder.InitialCatalog);

        Guid neighborTenant = Guid.NewGuid();
        Guid workspace = Guid.NewGuid();
        Guid defaultProject = Guid.NewGuid();
        Guid expiredProject = Guid.NewGuid();
        Guid freshProject = Guid.NewGuid();
        Guid neighborProject = Guid.NewGuid();
        DateTimeOffset cutoff = DateTimeOffset.UtcNow.AddDays(-7);
        await using SqlConnection product = new(d.TenantCatalogConnectionString);
        await product.OpenAsync();
        await product.ExecuteAsync(
            """
            INSERT INTO dbo.Tenants (Id, Name, Slug, Tier) VALUES
                (@TenantId, N'Retention selected', N'retention-selected', N'Standard'),
                (@NeighborTenant, N'Retention neighbor', N'retention-neighbor', N'Standard');
            INSERT INTO dbo.TenantWorkspaces (Id, TenantId, Name, DefaultProjectId) VALUES
                (@Workspace, @TenantId, N'Selected', @DefaultProject),
                (@NeighborWorkspace, @NeighborTenant, N'Neighbor', @NeighborDefault);
            INSERT INTO dbo.Projects (Id, TenantId, WorkspaceId, Name, CreatedUtc, IsDeleted, DeletedUtc) VALUES
                (@DefaultProject, @TenantId, @Workspace, N'default', @Old, 1, @Old),
                (@ExpiredProject, @TenantId, @Workspace, N'expired', @Old, 1, @Old),
                (@FreshProject, @TenantId, @Workspace, N'fresh', @Old, 1, @Fresh),
                (@NeighborDefault, @NeighborTenant, @NeighborWorkspace, N'default', @Old, 0, NULL),
                (@NeighborProject, @NeighborTenant, @NeighborWorkspace, N'expired-neighbor', @Old, 1, @Old);
            """,
            new
            {
                d.TenantId, NeighborTenant = neighborTenant, Workspace = workspace, DefaultProject = defaultProject,
                ExpiredProject = expiredProject, FreshProject = freshProject, NeighborProject = neighborProject,
                NeighborWorkspace = Guid.NewGuid(), NeighborDefault = Guid.NewGuid(),
                Old = cutoff.AddDays(-1), Fresh = cutoff.AddDays(1),
            });

        var topology = new StubOptionsMonitor(new SqlTopologyOptions
        {
            Mode = SqlTopologyMode.SystemWithPerTenantCatalogs,
            TenantCatalogConnectionStringTemplate = BuildMasterTemplateConnectionString(tenantBuilder),
        });
        using MemoryCache cache = new(new MemoryCacheOptions());
        ISystemSqlConnectionFactory system = new DedicatedSystemSqlConnectionFactory(d.SystemCatalogConnectionString);
        var inner = new TenantDatabaseResolver(new DapperTenantDatabaseBindingRepository(system), cache, topology,
            new StubPersistenceOptionsMonitor(new ArchLucidPersistenceOptions()), d.SystemCatalogConnectionString);
        var scope = new AmbientTestScopeContextProvider();
        var routing = new ScopedRoutingSqlConnectionFactory(d.SystemCatalogConnectionString, system,
            new CatalogGuardedTenantDatabaseResolver(inner, system, topology), scope, topology);
        var directory = new Mock<ITenantRepository>(MockBehavior.Strict);
        directory.Setup(r => r.ListAsync(CancellationToken.None)).ReturnsAsync([new TenantRecord { Id = d.TenantId }]);
        var purge = new SqlArchitectureProjectRetentionPurgeService(new DelegatingTenantSqlConnectionFactory(routing, scope, topology),
            directory.Object, topology, NullLogger<SqlArchitectureProjectRetentionPurgeService>.Instance);

        IReadOnlyList<ArchitectureProjectPurgeDeletion> deletions = await purge.PurgeExpiredAsync(cutoff, CancellationToken.None);

        deletions.Should().Equal(new ArchitectureProjectPurgeDeletion(expiredProject, d.TenantId, workspace));
        Guid[] protectedProjects = [defaultProject, freshProject, neighborProject];
        IEnumerable<Guid> remaining = await product.QueryAsync<Guid>("SELECT Id FROM dbo.Projects WHERE Id IN @Ids",
            new { Ids = protectedProjects });
        remaining.Should().BeEquivalentTo(protectedProjects);
        (await product.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM dbo.Projects WHERE Id = @Id",
            new { Id = expiredProject })).Should().Be(0);
    }

    private sealed class AmbientTestScopeContextProvider : IScopeContextProvider
    {
        public ScopeContext GetCurrentScope() => AmbientScopeContext.CurrentOverride ?? new ScopeContext();
    }

    private sealed record PreparedTopologyDatabases(
        string SystemCatalogConnectionString,
        string TenantCatalogConnectionString,
        Guid TenantId);

    private static PreparedTopologyDatabases PrepareTopologyDatabasesOrSkip()
    {
        Guid tenantId = Guid.NewGuid();

        string sysName = "ArchLucidTopoSys" + Guid.NewGuid().ToString("N");
        string tntName = "ArchLucidTopoTnt" + Guid.NewGuid().ToString("N");

        string systemCatalogConnectionString;
        string tenantCatalogConnectionString;

        try
        {
            systemCatalogConnectionString =
                SqlServerIntegrationTestConnections.CreateEphemeralApiDatabaseConnectionString(sysName);
            tenantCatalogConnectionString =
                SqlServerIntegrationTestConnections.CreateEphemeralApiDatabaseConnectionString(tntName);
        }
        catch (InvalidOperationException ex)
        {
            Skip.If(true, ex.Message);
            throw new InvalidOperationException("Unreachable: Skip.If should throw.", ex);
        }

        try
        {
            SqlServerTestCatalogCommands.EnsureCatalogExists(systemCatalogConnectionString);
            SqlServerTestCatalogCommands.EnsureCatalogExists(tenantCatalogConnectionString);
            DatabaseMigrator.RunSystem(systemCatalogConnectionString);
            DatabaseMigrator.RunTenant(tenantCatalogConnectionString);
        }
        catch (Exception ex)
        {
            Skip.If(true, SqlServerPersistenceFixture.SqlServerUnavailableSkipReason + " " + ex.Message);
            throw new InvalidOperationException("Unreachable: Skip.If should throw.", ex);
        }

        return new PreparedTopologyDatabases(systemCatalogConnectionString, tenantCatalogConnectionString, tenantId);
    }

    private static async Task TableShouldExistAsync(string connectionString, string tableName, bool expected)
    {
        await using SqlConnection connection = new(connectionString);
        await connection.OpenAsync(CancellationToken.None);
        int bit = await connection.QuerySingleAsync<int>(
            """
            SELECT CASE WHEN OBJECT_ID(@FullName, N'U') IS NULL THEN 0 ELSE 1 END;
            """,
            new { FullName = "dbo." + tableName });

        (bit != 0).Should().Be(expected, $"table {tableName} existence should be {expected}");
    }

    private static string BuildMasterTemplateConnectionString(SqlConnectionStringBuilder tenantBuilder)
    {
        SqlConnectionStringBuilder clone = new(tenantBuilder.ConnectionString)
        {
            InitialCatalog = "master",
        };

        return clone.ConnectionString;
    }

    private static async Task SeedSystemTenantAndBindingAsync(
        string systemCatalogConnectionString,
        Guid tenantId,
        string sqlLogicalDatabaseName)
    {
        await using SqlConnection connection = new(systemCatalogConnectionString);
        await connection.OpenAsync(CancellationToken.None);

        string slug = "topo-" + tenantId.ToString("N");

        await connection.ExecuteAsync(
            """
            IF NOT EXISTS (SELECT 1 FROM dbo.Tenants WHERE Id = @Id)
                INSERT INTO dbo.Tenants (Id, Name, Slug, Tier)
                VALUES (@Id, @Name, @Slug, N'Standard');
            """,
            new
            {
                Id = tenantId,
                Name = "topology routing tenant",
                Slug = slug,
            });

        DapperTenantDatabaseBindingRepository repo =
            new(new DedicatedSystemSqlConnectionFactory(systemCatalogConnectionString));

        await repo.UpsertPendingAsync(tenantId, sqlLogicalDatabaseName, CancellationToken.None);
        await repo.MarkActiveAsync(tenantId, CancellationToken.None);
    }

    private sealed class FixedScopeContextProvider(Guid tenantId) : IScopeContextProvider
    {
        public ScopeContext GetCurrentScope()
        {
            return new ScopeContext { TenantId = tenantId };
        }
    }

    private sealed class StubOptionsMonitor(SqlTopologyOptions value) : IOptionsMonitor<SqlTopologyOptions>
    {
        private readonly SqlTopologyOptions _value = value ?? throw new ArgumentNullException(nameof(value));

        public SqlTopologyOptions CurrentValue => _value;

        public SqlTopologyOptions Get(string? name) => _value;

        public IDisposable OnChange(Action<SqlTopologyOptions, string?> listener) => new EmptyDisposable();
    }

    private sealed class StubPersistenceOptionsMonitor(ArchLucidPersistenceOptions value)
        : IOptionsMonitor<ArchLucidPersistenceOptions>
    {
        private readonly ArchLucidPersistenceOptions _value = value ?? throw new ArgumentNullException(nameof(value));

        public ArchLucidPersistenceOptions CurrentValue => _value;

        public ArchLucidPersistenceOptions Get(string? name) => _value;

        public IDisposable OnChange(Action<ArchLucidPersistenceOptions, string?> listener) => new EmptyDisposable();
    }

    private sealed class EmptyDisposable : IDisposable
    {
        public void Dispose()
        {
        }
    }
}

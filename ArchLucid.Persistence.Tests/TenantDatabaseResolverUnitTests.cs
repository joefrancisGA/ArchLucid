using ArchLucid.Core.Configuration;
using ArchLucid.Core.Tenancy;

using ArchLucid.Persistence.Data.Infrastructure;
using ArchLucid.Persistence.Tenancy;

using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

using Moq;

namespace ArchLucid.Persistence.Tests;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class TenantDatabaseResolverUnitTests
{
    [Fact]
    public async Task SingleCatalog_ignores_binding_repository_and_returns_primary_catalog_connection_string()
    {
        ITenantDatabaseBindingRepository bindings = new ThrowingTenantDatabaseBindingRepository();
        IMemoryCache cache = new MemoryCache(new MemoryCacheOptions());
        IOptionsMonitor<SqlTopologyOptions> topology =
            new StubOptionsMonitor<SqlTopologyOptions>(new SqlTopologyOptions { Mode = SqlTopologyMode.SingleCatalog });
        const string primary =
            "Server=localhost;Database=SharedCatalog;User Id=x;Password=y;Encrypt=True;TrustServerCertificate=True;";
        string normalizedPrimary = SqlConnectionStringSecurity.EnsureSqlClientEncryptMandatory(primary);
        IOptionsMonitor<ArchLucidPersistenceOptions> persistence =
            new StubOptionsMonitor<ArchLucidPersistenceOptions>(new ArchLucidPersistenceOptions());
        TenantDatabaseResolver resolver = new(bindings, cache, topology, persistence, primary);

        string resolved =
            await resolver.ResolveTenantConnectionStringAsync(Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
                CancellationToken.None);

        resolved.Should().Be(normalizedPrimary);
    }

    [Fact]
    public async Task PerTenant_resolves_template_with_bound_logical_database_name()
    {
        Guid tenantId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
        ITenantDatabaseBindingRepository bindings = new RecordingBindingsRepository(
            new TenantDatabaseBindingRecord
            {
                TenantId = tenantId,
                SqlLogicalDatabaseName = "TenantCatalogA",
                ProvisioningState = TenantDatabaseProvisioningState.Active,
            });

        IMemoryCache cache = new MemoryCache(new MemoryCacheOptions());
        const string template = "Server=localhost;Database=__placeholder;User Id=x;Password=y;Encrypt=True;TrustServerCertificate=True;";
        IOptionsMonitor<SqlTopologyOptions> topology = new StubOptionsMonitor<SqlTopologyOptions>(
            new SqlTopologyOptions
            {
                Mode = SqlTopologyMode.SystemWithPerTenantCatalogs,
                TenantCatalogConnectionStringTemplate = template,
                TenantBindingCacheSeconds = 60,
            });

        const string primary =
            "Server=localhost;Database=SystemCatalog;User Id=x;Password=y;Encrypt=True;TrustServerCertificate=True;";
        IOptionsMonitor<ArchLucidPersistenceOptions> persistence =
            new StubOptionsMonitor<ArchLucidPersistenceOptions>(new ArchLucidPersistenceOptions());
        TenantDatabaseResolver resolver = new(bindings, cache, topology, persistence, primary);

        string resolved = await resolver.ResolveTenantConnectionStringAsync(tenantId, CancellationToken.None);

        SqlConnectionStringBuilder builder = new(resolved);
        builder.InitialCatalog.Should().Be("TenantCatalogA");
    }

    [Fact]
    public async Task TryResolveReadOnly_returns_null_when_template_unset()
    {
        Guid tenantId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");
        ITenantDatabaseBindingRepository bindings = new RecordingBindingsRepository(
            new TenantDatabaseBindingRecord
            {
                TenantId = tenantId,
                SqlLogicalDatabaseName = "TenantCatalogB",
                ProvisioningState = TenantDatabaseProvisioningState.Active,
            });

        IMemoryCache cache = new MemoryCache(new MemoryCacheOptions());
        IOptionsMonitor<SqlTopologyOptions> topology = new StubOptionsMonitor<SqlTopologyOptions>(
            new SqlTopologyOptions
            {
                Mode = SqlTopologyMode.SystemWithPerTenantCatalogs,
                TenantCatalogConnectionStringTemplate =
                    "Server=localhost;Database=__placeholder;User Id=x;Password=y;Encrypt=True;TrustServerCertificate=True;",
            });

        IOptionsMonitor<ArchLucidPersistenceOptions> persistence =
            new StubOptionsMonitor<ArchLucidPersistenceOptions>(new ArchLucidPersistenceOptions());

        const string primary =
            "Server=localhost;Database=SystemCatalog;User Id=x;Password=y;Encrypt=True;TrustServerCertificate=True;";
        TenantDatabaseResolver resolver = new(bindings, cache, topology, persistence, primary);

        string? readOnly = await resolver.TryResolveReadOnlyConnectionStringAsync(tenantId, CancellationToken.None);

        readOnly.Should().BeNull();
    }

    [Fact]
    public async Task TryResolveReadOnly_applies_template_with_bound_logical_database_name()
    {
        Guid tenantId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd");
        ITenantDatabaseBindingRepository bindings = new RecordingBindingsRepository(
            new TenantDatabaseBindingRecord
            {
                TenantId = tenantId,
                SqlLogicalDatabaseName = "TenantCatalogRead",
                ProvisioningState = TenantDatabaseProvisioningState.Active,
            });

        IMemoryCache cache = new MemoryCache(new MemoryCacheOptions());
        const string readTemplate =
            "Server=replica.local;Database=__placeholder;Application Intent=ReadOnly;User Id=x;Password=y;Encrypt=True;TrustServerCertificate=True;";
        IOptionsMonitor<SqlTopologyOptions> topology = new StubOptionsMonitor<SqlTopologyOptions>(
            new SqlTopologyOptions
            {
                Mode = SqlTopologyMode.SystemWithPerTenantCatalogs,
                TenantCatalogConnectionStringTemplate =
                    "Server=localhost;Database=__placeholder;User Id=x;Password=y;Encrypt=True;TrustServerCertificate=True;",
            });

        IOptionsMonitor<ArchLucidPersistenceOptions> persistence =
            new StubOptionsMonitor<ArchLucidPersistenceOptions>(
                new ArchLucidPersistenceOptions { ReadOnlyConnectionStringTemplate = readTemplate });

        const string primary =
            "Server=localhost;Database=SystemCatalog;User Id=x;Password=y;Encrypt=True;TrustServerCertificate=True;";
        TenantDatabaseResolver resolver = new(bindings, cache, topology, persistence, primary);

        string? readOnly = await resolver.TryResolveReadOnlyConnectionStringAsync(tenantId, CancellationToken.None);

        SqlConnectionStringBuilder builder = new(readOnly!);
        builder.InitialCatalog.Should().Be("TenantCatalogRead");
        builder.ApplicationIntent.Should().Be(ApplicationIntent.ReadOnly);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task PerTenant_uses_the_current_template_on_a_cache_hit(bool readOnly)
    {
        Guid tenantId = Guid.NewGuid();
        ITenantDatabaseBindingRepository bindings = new RecordingBindingsRepository(new TenantDatabaseBindingRecord
        {
            TenantId = tenantId,
            SqlLogicalDatabaseName = "TenantCatalog",
            ProvisioningState = TenantDatabaseProvisioningState.Active,
        });
        using MemoryCache cache = new(new MemoryCacheOptions());
        SqlTopologyOptions topology = new()
        {
            Mode = SqlTopologyMode.SystemWithPerTenantCatalogs,
            TenantCatalogConnectionStringTemplate = "Server=old-primary;Database=placeholder",
        };
        ArchLucidPersistenceOptions persistence = new()
        {
            ReadOnlyConnectionStringTemplate = "Server=old-replica;Database=placeholder;Application Intent=ReadOnly",
        };
        TenantDatabaseResolver resolver = new(
            bindings,
            cache,
            new StubOptionsMonitor<SqlTopologyOptions>(topology),
            new StubOptionsMonitor<ArchLucidPersistenceOptions>(persistence),
            "Server=system;Database=SystemCatalog");

        SqlConnectionStringBuilder before = new(await ResolveAsync());
        before.DataSource.Should().Be(readOnly ? "old-replica" : "old-primary");

        topology.TenantCatalogConnectionStringTemplate = "Server=new-primary;Database=placeholder";
        persistence.ReadOnlyConnectionStringTemplate = "Server=new-replica;Database=placeholder;Application Intent=ReadOnly";

        SqlConnectionStringBuilder after = new(await ResolveAsync());
        after.DataSource.Should().Be(readOnly ? "new-replica" : "new-primary");
        after.InitialCatalog.Should().Be("TenantCatalog");

        async Task<string> ResolveAsync() => readOnly
            ? (await resolver.TryResolveReadOnlyConnectionStringAsync(tenantId, CancellationToken.None))!
            : await resolver.ResolveTenantConnectionStringAsync(tenantId, CancellationToken.None);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task PerTenant_cleared_catalog_template_fails_closed_even_with_warm_cache(bool readOnly)
    {
        Guid tenantId = Guid.NewGuid();
        ITenantDatabaseBindingRepository bindings = new RecordingBindingsRepository(new TenantDatabaseBindingRecord
        {
            TenantId = tenantId,
            SqlLogicalDatabaseName = "TenantCatalog",
            ProvisioningState = TenantDatabaseProvisioningState.Active,
        });
        using MemoryCache cache = new(new MemoryCacheOptions());
        SqlTopologyOptions topology = new()
        {
            Mode = SqlTopologyMode.SystemWithPerTenantCatalogs,
            TenantCatalogConnectionStringTemplate = "Server=primary;Database=placeholder",
        };
        ArchLucidPersistenceOptions persistence = new()
        {
            ReadOnlyConnectionStringTemplate = "Server=replica;Database=placeholder;Application Intent=ReadOnly",
        };
        TenantDatabaseResolver resolver = new(
            bindings,
            cache,
            new StubOptionsMonitor<SqlTopologyOptions>(topology),
            new StubOptionsMonitor<ArchLucidPersistenceOptions>(persistence),
            "Server=system;Database=SystemCatalog");

        if (readOnly)
            (await resolver.TryResolveReadOnlyConnectionStringAsync(tenantId, CancellationToken.None)).Should().NotBeNullOrWhiteSpace();
        else
            (await resolver.ResolveTenantConnectionStringAsync(tenantId, CancellationToken.None)).Should().NotBeNullOrWhiteSpace();

        topology.TenantCatalogConnectionStringTemplate = " ";

        Func<Task> act = async () =>
        {
            if (readOnly)
                _ = await resolver.TryResolveReadOnlyConnectionStringAsync(tenantId, CancellationToken.None);
            else
                _ = await resolver.ResolveTenantConnectionStringAsync(tenantId, CancellationToken.None);
        };

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*TenantCatalogConnectionStringTemplate is required*");
    }

    [Theory]
    [InlineData("missing")]
    [InlineData("pending")]
    [InlineData("foreign")]
    [InlineData("unnamed")]
    public async Task Bad_binding_is_rejected_by_both_projection_paths(string condition)
    {
        Guid tenant = Guid.NewGuid();
        using MemoryCache cache = new(new MemoryCacheOptions());
        var bindings = new Mock<ITenantDatabaseBindingRepository>(MockBehavior.Strict);
        bindings.Setup(b => b.GetByTenantIdAsync(tenant, CancellationToken.None))
            .ReturnsAsync(condition == "missing" ? null : new TenantDatabaseBindingRecord
            {
                TenantId = condition == "foreign" ? Guid.NewGuid() : tenant,
                ProvisioningState = condition == "pending" ? TenantDatabaseProvisioningState.Pending : TenantDatabaseProvisioningState.Active,
                SqlLogicalDatabaseName = condition == "unnamed" ? " " : "TenantA",
            });
        TenantDatabaseResolver resolver = CreatePerTenantResolver(bindings.Object, cache);

        await Assert.ThrowsAsync<TenantIsolationException>(() =>
            resolver.ResolveTenantConnectionStringAsync(tenant, CancellationToken.None));
        await Assert.ThrowsAsync<TenantIsolationException>(() =>
            resolver.TryResolveReadOnlyConnectionStringAsync(tenant, CancellationToken.None));
    }

    [Fact]
    public async Task PerTenant_empty_tenant_id_throws_TenantIsolationException_on_resolve_and_readonly()
    {
        using MemoryCache cache = new(new MemoryCacheOptions());
        Mock<ITenantDatabaseBindingRepository> bindings = new(MockBehavior.Strict);
        TenantDatabaseResolver resolver = CreatePerTenantResolver(bindings.Object, cache);

        await Assert.ThrowsAsync<TenantIsolationException>(() =>
            resolver.ResolveTenantConnectionStringAsync(Guid.Empty, CancellationToken.None));
        await Assert.ThrowsAsync<TenantIsolationException>(() =>
            resolver.TryResolveReadOnlyConnectionStringAsync(Guid.Empty, CancellationToken.None));

        bindings.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Invalidating_a_binding_discards_both_cached_routes_and_a_failed_binding_is_not_reused()
    {
        Guid tenant = Guid.NewGuid();
        using MemoryCache cache = new(new MemoryCacheOptions());
        var bindings = new Mock<ITenantDatabaseBindingRepository>(MockBehavior.Strict);
        var row = new TenantDatabaseBindingRecord
        {
            TenantId = tenant, SqlLogicalDatabaseName = "TenantA", ProvisioningState = TenantDatabaseProvisioningState.Active,
        };
        bindings.Setup(b => b.GetByTenantIdAsync(tenant, CancellationToken.None)).ReturnsAsync(() => row);
        TenantDatabaseResolver resolver = CreatePerTenantResolver(bindings.Object, cache);
        await resolver.ResolveTenantConnectionStringAsync(tenant, CancellationToken.None);
        await resolver.TryResolveReadOnlyConnectionStringAsync(tenant, CancellationToken.None);
        row = new TenantDatabaseBindingRecord
        {
            TenantId = tenant, SqlLogicalDatabaseName = "TenantA", ProvisioningState = TenantDatabaseProvisioningState.Failed,
        };

        resolver.InvalidateCachedTenantConnectionString(tenant);

        await Assert.ThrowsAsync<TenantIsolationException>(() =>
            resolver.ResolveTenantConnectionStringAsync(tenant, CancellationToken.None));
        await Assert.ThrowsAsync<TenantIsolationException>(() =>
            resolver.TryResolveReadOnlyConnectionStringAsync(tenant, CancellationToken.None));
    }

    [Fact]
    public async Task Cached_route_is_rejected_when_binding_becomes_pending_without_explicit_invalidate()
    {
        Guid tenant = Guid.NewGuid();
        using MemoryCache cache = new(new MemoryCacheOptions());
        var bindings = new Mock<ITenantDatabaseBindingRepository>(MockBehavior.Strict);
        TenantDatabaseBindingRecord row = new()
        {
            TenantId = tenant,
            SqlLogicalDatabaseName = "TenantA",
            ProvisioningState = TenantDatabaseProvisioningState.Active,
        };
        bindings.Setup(b => b.GetByTenantIdAsync(tenant, CancellationToken.None)).ReturnsAsync(() => row);
        TenantDatabaseResolver resolver = CreatePerTenantResolver(bindings.Object, cache);

        string first = await resolver.ResolveTenantConnectionStringAsync(tenant, CancellationToken.None);
        first.Should().Contain("TenantA");

        row = new TenantDatabaseBindingRecord
        {
            TenantId = tenant,
            SqlLogicalDatabaseName = "TenantA",
            ProvisioningState = TenantDatabaseProvisioningState.Pending,
        };

        await Assert.ThrowsAsync<TenantIsolationException>(() =>
            resolver.ResolveTenantConnectionStringAsync(tenant, CancellationToken.None));
    }

    [Fact]
    public async Task Cached_route_is_rejected_when_logical_database_name_changes()
    {
        Guid tenant = Guid.NewGuid();
        using MemoryCache cache = new(new MemoryCacheOptions());
        var bindings = new Mock<ITenantDatabaseBindingRepository>(MockBehavior.Strict);
        TenantDatabaseBindingRecord row = new()
        {
            TenantId = tenant,
            SqlLogicalDatabaseName = "TenantOld",
            ProvisioningState = TenantDatabaseProvisioningState.Active,
        };
        bindings.Setup(b => b.GetByTenantIdAsync(tenant, CancellationToken.None)).ReturnsAsync(() => row);
        TenantDatabaseResolver resolver = CreatePerTenantResolver(bindings.Object, cache);

        await resolver.ResolveTenantConnectionStringAsync(tenant, CancellationToken.None);

        row = new TenantDatabaseBindingRecord
        {
            TenantId = tenant,
            SqlLogicalDatabaseName = "TenantNew",
            ProvisioningState = TenantDatabaseProvisioningState.Active,
        };

        string resolved = await resolver.ResolveTenantConnectionStringAsync(tenant, CancellationToken.None);
        new SqlConnectionStringBuilder(resolved).InitialCatalog.Should().Be("TenantNew");
    }

    private static TenantDatabaseResolver CreatePerTenantResolver(ITenantDatabaseBindingRepository bindings, IMemoryCache cache) =>
        new(bindings, cache,
            new StubOptionsMonitor<SqlTopologyOptions>(new SqlTopologyOptions
            {
                Mode = SqlTopologyMode.SystemWithPerTenantCatalogs,
                TenantCatalogConnectionStringTemplate = "Server=primary;Initial Catalog=Template",
            }),
            new StubOptionsMonitor<ArchLucidPersistenceOptions>(new ArchLucidPersistenceOptions
            {
                ReadOnlyConnectionStringTemplate = "Server=replica;Initial Catalog=Template",
            }),
            "Server=system;Initial Catalog=ControlPlane");

    private sealed class ThrowingTenantDatabaseBindingRepository : ITenantDatabaseBindingRepository
    {
        public Task<TenantDatabaseBindingRecord?> GetByTenantIdAsync(Guid tenantId, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("Bindings must not load in single-catalog mode.");

        public Task<IReadOnlyList<TenantDatabaseBindingRecord>> ListBindingsWithStateAsync(
            TenantDatabaseProvisioningState state,
            CancellationToken cancellationToken) =>
            throw new InvalidOperationException("Bindings must not load in single-catalog mode.");

        public Task UpsertPendingAsync(Guid tenantId, string sqlLogicalDatabaseName, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("Bindings must not load in single-catalog mode.");

        public Task MarkActiveAsync(Guid tenantId, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("Bindings must not load in single-catalog mode.");

        public Task MarkFailedAsync(Guid tenantId, string errorMessage, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("Bindings must not load in single-catalog mode.");
    }

    private sealed class RecordingBindingsRepository(TenantDatabaseBindingRecord row) : ITenantDatabaseBindingRepository
    {
        public Task<TenantDatabaseBindingRecord?> GetByTenantIdAsync(Guid tenantId, CancellationToken cancellationToken) =>
            Task.FromResult(row.TenantId == tenantId ? row : null);

        public Task<IReadOnlyList<TenantDatabaseBindingRecord>> ListBindingsWithStateAsync(
            TenantDatabaseProvisioningState state,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<TenantDatabaseBindingRecord>>([]);

        public Task UpsertPendingAsync(Guid tenantId, string sqlLogicalDatabaseName, CancellationToken cancellationToken) =>
            Task.CompletedTask;

        public Task MarkActiveAsync(Guid tenantId, CancellationToken cancellationToken) => Task.CompletedTask;

        public Task MarkFailedAsync(Guid tenantId, string errorMessage, CancellationToken cancellationToken) =>
            Task.CompletedTask;
    }

    private sealed class StubOptionsMonitor<T>(T value) : IOptionsMonitor<T>
        where T : class
    {
        private readonly T _value = value ?? throw new ArgumentNullException(nameof(value));

        public T CurrentValue => _value;

        public T Get(string? name) => _value;

        public IDisposable OnChange(Action<T, string?> listener) => new EmptyDisposable();
    }

    private sealed class EmptyDisposable : IDisposable
    {
        public void Dispose()
        {
        }
    }
}

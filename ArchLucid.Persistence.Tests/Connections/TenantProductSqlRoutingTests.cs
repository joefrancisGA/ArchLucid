using ArchLucid.Core.Configuration;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Tenancy;
using ArchLucid.Persistence.Connections;
using ArchLucid.Persistence.Data.Infrastructure;

using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using Moq;

namespace ArchLucid.Persistence.Tests.Connections;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class TenantProductSqlRoutingTests
{
    private const string SystemCatalog = "Server=system;Initial Catalog=ControlPlane";

    [Theory]
    [InlineData("Server=replica;Initial Catalog=controlplane", SystemCatalog)]
    [InlineData("Server=replica", SystemCatalog)]
    [InlineData("Server=replica;Initial Catalog=TenantA", "")]
    public async Task Invalid_replica_catalog_is_rejected_without_falling_back_to_primary(string candidate, string system)
    {
        Guid tenant = Guid.NewGuid();
        using CancellationTokenSource cancellation = new();
        var primary = new Mock<ISqlConnectionFactory>(MockBehavior.Strict);
        var systemFactory = new Mock<ISystemSqlConnectionFactory>(MockBehavior.Strict);
        systemFactory.SetupGet(factory => factory.SystemConnectionString).Returns(system);
        var resolver = new Mock<ITenantDatabaseResolver>(MockBehavior.Strict);
        resolver.Setup(r => r.TryResolveReadOnlyConnectionStringAsync(tenant, cancellation.Token)).ReturnsAsync(candidate);
        var subject = new ReadOnlyDbConnectionFactory(primary.Object, systemFactory.Object, resolver.Object,
            Scope(tenant), Monitor(new ArchLucidPersistenceOptions { ReadOnlyConnectionStringTemplate = "configured" }),
            Topology(SqlTopologyMode.SystemWithPerTenantCatalogs), Microsoft.Extensions.Options.Options.Create(new SqlOpenResilienceOptions()),
            NullLogger<ReadOnlyDbConnectionFactory>.Instance);

        await Assert.ThrowsAsync<TenantIsolationException>(() => subject.CreateOpenConnectionAsync(cancellation.Token));
        primary.VerifyNoOtherCalls();
        systemFactory.Verify(factory => factory.CreateOpenConnectionAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ReadOnly_open_fails_closed_when_tenant_is_missing_in_per_tenant_topology()
    {
        var primary = new Mock<ISqlConnectionFactory>(MockBehavior.Strict);
        var systemFactory = new Mock<ISystemSqlConnectionFactory>(MockBehavior.Strict);
        var resolver = new Mock<ITenantDatabaseResolver>(MockBehavior.Strict);
        var subject = new ReadOnlyDbConnectionFactory(
            primary.Object,
            systemFactory.Object,
            resolver.Object,
            Scope(Guid.Empty),
            Monitor(new ArchLucidPersistenceOptions { ReadOnlyConnectionStringTemplate = "Server=replica;Initial Catalog=__db" }),
            Topology(SqlTopologyMode.SystemWithPerTenantCatalogs),
            Microsoft.Extensions.Options.Options.Create(new SqlOpenResilienceOptions()),
            NullLogger<ReadOnlyDbConnectionFactory>.Instance);

        await Assert.ThrowsAsync<TenantIsolationException>(() => subject.CreateOpenConnectionAsync(CancellationToken.None));
        primary.VerifyNoOtherCalls();
        resolver.VerifyNoOtherCalls();
        systemFactory.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Explicit_product_open_does_not_delegate_when_tenant_is_missing_but_preserves_system_path()
    {
        var primary = new Mock<ISqlConnectionFactory>(MockBehavior.Strict);
        var resolver = new Mock<ITenantDatabaseResolver>(MockBehavior.Strict);
        var systemFactory = new Mock<ISystemSqlConnectionFactory>(MockBehavior.Strict);
        await using SqlConnection expected = new();
        systemFactory.Setup(factory => factory.CreateOpenConnectionAsync(CancellationToken.None)).ReturnsAsync(expected);
        var topology = Topology(SqlTopologyMode.SystemWithPerTenantCatalogs);
        IScopeContextProvider empty = Scope(Guid.Empty);
        var product = new DelegatingTenantSqlConnectionFactory(primary.Object, empty, topology);
        var general = new ScopedRoutingSqlConnectionFactory(SystemCatalog, systemFactory.Object,
            resolver.Object, empty, topology);

        await Assert.ThrowsAsync<TenantIsolationException>(() => product.CreateOpenConnectionAsync(CancellationToken.None));
        primary.VerifyNoOtherCalls();
        Assert.Same(expected, await general.CreateOpenConnectionAsync(CancellationToken.None));
        resolver.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(SqlTopologyMode.SystemWithPerTenantCatalogs, true)]
    [InlineData(SqlTopologyMode.SingleCatalog, false)]
    public async Task Product_open_delegates_with_a_valid_tenant_or_in_legacy_single_catalog_mode(
        SqlTopologyMode mode, bool hasTenant)
    {
        using CancellationTokenSource cancellation = new();
        await using SqlConnection expected = new();
        var primary = new Mock<ISqlConnectionFactory>(MockBehavior.Strict);
        primary.Setup(factory => factory.CreateOpenConnectionAsync(cancellation.Token)).ReturnsAsync(expected);
        var subject = new DelegatingTenantSqlConnectionFactory(
            primary.Object, Scope(hasTenant ? Guid.NewGuid() : Guid.Empty), Topology(mode));

        Assert.Same(expected, await subject.CreateOpenConnectionAsync(cancellation.Token));
    }

    private static IScopeContextProvider Scope(Guid tenant)
    {
        var scope = new Mock<IScopeContextProvider>(MockBehavior.Strict);
        scope.Setup(provider => provider.GetCurrentScope()).Returns(new ScopeContext { TenantId = tenant });
        return scope.Object;
    }

    private static IOptionsMonitor<SqlTopologyOptions> Topology(SqlTopologyMode mode) =>
        Monitor(new SqlTopologyOptions { Mode = mode });

    private static IOptionsMonitor<T> Monitor<T>(T value) where T : class
    {
        var options = new Mock<IOptionsMonitor<T>>(MockBehavior.Strict);
        options.SetupGet(o => o.CurrentValue).Returns(value);
        return options.Object;
    }
}

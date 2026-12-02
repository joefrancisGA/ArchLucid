using ArchLucid.Core.Configuration;
using ArchLucid.Core.Tenancy;
using ArchLucid.Persistence.Connections;
using ArchLucid.Persistence.Options;
using ArchLucid.Persistence.Tenancy;

using Moq;

namespace ArchLucid.Persistence.Tests.Connections;

[Trait("Category", "Unit")]
public sealed class CatalogGuardedTenantDatabaseResolverTests
{
    private const string SystemCatalog = "Server=test;Database=ControlPlane";
    private const string ProductCatalog = "Server=test;Database=ProductTest";

    [Theory]
    [InlineData(false, "Server=test;Database=controlplane")]
    [InlineData(true, "Server=test;Database=controlplane")]
    [InlineData(false, "Server=test")]
    [InlineData(true, "Server=test")]
    public async Task Per_tenant_resolution_rejects_system_or_implicit_catalogs(bool readOnly, string connection)
    {
        Guid tenantId = Guid.NewGuid();
        using CancellationTokenSource source = new();
        var inner = new Mock<ITenantDatabaseResolver>(MockBehavior.Strict);
        if (readOnly)
            inner.Setup(r => r.TryResolveReadOnlyConnectionStringAsync(tenantId, source.Token)).ReturnsAsync(connection);
        else
            inner.Setup(r => r.ResolveTenantConnectionStringAsync(tenantId, source.Token)).ReturnsAsync(connection);
        CatalogGuardedTenantDatabaseResolver resolver = CreateResolver(inner, SqlTopologyMode.SystemWithPerTenantCatalogs);
        Func<Task> act = async () =>
        {
            if (readOnly)
                await resolver.TryResolveReadOnlyConnectionStringAsync(tenantId, source.Token);
            else
                await resolver.ResolveTenantConnectionStringAsync(tenantId, source.Token);
        };

        await act.Should().ThrowAsync<TenantIsolationException>();
    }

    [Theory]
    [InlineData(SqlTopologyMode.SystemWithPerTenantCatalogs, ProductCatalog)]
    [InlineData(SqlTopologyMode.SingleCatalog, SystemCatalog)]
    public async Task Valid_primary_and_optional_replica_preserve_existing_contract(SqlTopologyMode mode, string connection)
    {
        Guid tenantId = Guid.NewGuid();
        var inner = new Mock<ITenantDatabaseResolver>(MockBehavior.Strict);
        inner.Setup(r => r.ResolveTenantConnectionStringAsync(tenantId, CancellationToken.None)).ReturnsAsync(connection);
        inner.SetupSequence(r => r.TryResolveReadOnlyConnectionStringAsync(tenantId, CancellationToken.None))
            .ReturnsAsync(connection)
            .ReturnsAsync((string?)null);
        inner.Setup(r => r.InvalidateCachedTenantConnectionString(tenantId));
        CatalogGuardedTenantDatabaseResolver resolver = CreateResolver(inner, mode);

        (await resolver.ResolveTenantConnectionStringAsync(tenantId, CancellationToken.None)).Should().Be(connection);
        (await resolver.TryResolveReadOnlyConnectionStringAsync(tenantId, CancellationToken.None)).Should().Be(connection);
        (await resolver.TryResolveReadOnlyConnectionStringAsync(tenantId, CancellationToken.None)).Should().BeNull();
        resolver.InvalidateCachedTenantConnectionString(tenantId);

        inner.Verify(r => r.InvalidateCachedTenantConnectionString(tenantId), Times.Once);
    }

    private static CatalogGuardedTenantDatabaseResolver CreateResolver(Mock<ITenantDatabaseResolver> inner, SqlTopologyMode mode)
    {
        var system = new Mock<ISystemSqlConnectionFactory>(MockBehavior.Strict);
        system.SetupGet(factory => factory.SystemConnectionString).Returns(SystemCatalog);
        return new(inner.Object, system.Object, new FixedOptionsMonitor<SqlTopologyOptions>(new() { Mode = mode }));
    }
}

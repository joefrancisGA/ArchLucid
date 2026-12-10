using ArchLucid.Core.Configuration;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Tenancy;
using ArchLucid.Persistence.Connections;

using FluentAssertions;

using Microsoft.Extensions.Options;

using Moq;

namespace ArchLucid.Persistence.Tests.Connections;

[Trait("Category", "Unit")]
public sealed class SecureNowProductLineSqlConnectionFactoryTests
{
    [Fact]
    public async Task Delegates_to_tenant_factory_when_split_disabled()
    {
        TestOptionsMonitor<SqlTopologyOptions> topology = new(new SqlTopologyOptions());
        ThrowingTenantConnectionFactory tenantFactory = new();

        SecureNowProductLineSqlConnectionFactory factory = CreateFactory(topology, tenantFactory);

        Func<Task> act = () => factory.CreateOpenConnectionAsync(CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("*tenant-factory-used*");
    }

    [Fact]
    public async Task Rejects_when_securenow_catalog_equals_architecture_catalog()
    {
        Guid tenantId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        string sharedCatalog = "archlucid_tenant_xyz_SecureNow";
        string connectionString =
            $"Server=test;Initial Catalog={sharedCatalog};Encrypt=True;TrustServerCertificate=True";

        TestOptionsMonitor<SqlTopologyOptions> topology = new(
            new SqlTopologyOptions { PhysicalProductLineCatalogSplitEnabled = true });

        Mock<ITenantSecureNowCatalogDatabaseResolver> secureNowResolver = new(MockBehavior.Strict);
        secureNowResolver
            .Setup(r => r.ResolveSecureNowCatalogConnectionStringAsync(tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(connectionString);

        Mock<ITenantDatabaseResolver> tenantResolver = new(MockBehavior.Strict);
        tenantResolver
            .Setup(r => r.ResolveTenantConnectionStringAsync(tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(connectionString);

        Mock<IScopeContextProvider> scope = new(MockBehavior.Strict);
        scope.Setup(s => s.GetCurrentScope()).Returns(new ScopeContext { TenantId = tenantId });

        Mock<ISystemSqlConnectionFactory> system = new(MockBehavior.Strict);
        system.Setup(s => s.SystemConnectionString)
            .Returns("Server=test;Initial Catalog=archlucid_system;Encrypt=True;TrustServerCertificate=True");

        SecureNowProductLineSqlConnectionFactory factory = new(
            new ThrowingTenantConnectionFactory(),
            secureNowResolver.Object,
            tenantResolver.Object,
            system.Object,
            scope.Object,
            topology);

        Func<Task> act = () => factory.CreateOpenConnectionAsync(CancellationToken.None);

        await act.Should().ThrowAsync<TenantIsolationException>()
            .WithMessage("*architecture tenant catalog*");
    }

    private static SecureNowProductLineSqlConnectionFactory CreateFactory(
        IOptionsMonitor<SqlTopologyOptions> topology,
        ISqlConnectionFactory tenantFactory)
    {
        Mock<ITenantSecureNowCatalogDatabaseResolver> secureNowResolver = new();
        Mock<ITenantDatabaseResolver> tenantResolver = new();
        Mock<ISystemSqlConnectionFactory> system = new();
        Mock<IScopeContextProvider> scope = new();

        return new SecureNowProductLineSqlConnectionFactory(
            tenantFactory,
            secureNowResolver.Object,
            tenantResolver.Object,
            system.Object,
            scope.Object,
            topology);
    }

    private sealed class ThrowingTenantConnectionFactory : ISqlConnectionFactory
    {
        public Task<Microsoft.Data.SqlClient.SqlConnection> CreateOpenConnectionAsync(CancellationToken cancellationToken) =>
            throw new InvalidOperationException("tenant-factory-used");
    }

    private sealed class TestOptionsMonitor<T>(T value) : IOptionsMonitor<T>
    {
        public T CurrentValue => value;

        public T Get(string? name) => value;

        public IDisposable? OnChange(Action<T, string?> listener) => null;
    }
}
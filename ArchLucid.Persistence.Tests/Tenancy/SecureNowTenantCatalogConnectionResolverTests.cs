using ArchLucid.Core.Configuration;
using ArchLucid.Core.Tenancy;
using ArchLucid.Persistence.Tenancy;

using FluentAssertions;

using Microsoft.Extensions.Options;

namespace ArchLucid.Persistence.Tests.Tenancy;

[Trait("Category", "Unit")]
public sealed class SecureNowTenantCatalogConnectionResolverTests
{
    [Fact]
    public void Returns_null_when_cutover_disabled()
    {
        Guid tenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        TestOptionsMonitor<SqlTopologyOptions> options = new(
            new SqlTopologyOptions
            {
                Mode = SqlTopologyMode.SystemWithPerTenantCatalogs,
                SecureNowCatalogConnectionStringTemplate = "Server=primary;Database=placeholder;Encrypt=True",
            });

        SecureNowTenantCatalogConnectionResolver resolver = new(options);

        resolver.TryResolveSecureNowCatalogConnectionString(tenantId).Should().BeNull();
    }

    [Fact]
    public void Resolves_logical_database_when_cutover_enabled()
    {
        Guid tenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        TestOptionsMonitor<SqlTopologyOptions> options = new(
            new SqlTopologyOptions
            {
                Mode = SqlTopologyMode.SystemWithPerTenantCatalogs,
                SecureNowPerTenantCatalogCutoverEnabled = true,
                SecureNowCatalogConnectionStringTemplate =
                    "Server=primary;Database=placeholder;Encrypt=True;TrustServerCertificate=True",
            });

        SecureNowTenantCatalogConnectionResolver resolver = new(options);

        string? connectionString = resolver.TryResolveSecureNowCatalogConnectionString(tenantId);

        connectionString.Should().NotBeNull();
        connectionString.Should().Contain(TenantDatabaseNaming.SecureNowSqlLogicalNameForTenant(tenantId));
        connectionString.Should().Contain("primary");
    }

    private sealed class TestOptionsMonitor<T>(T value) : IOptionsMonitor<T>
    {
        public T CurrentValue => value;

        public T Get(string? name) => value;

        public IDisposable? OnChange(Action<T, string?> listener) => null;
    }
}
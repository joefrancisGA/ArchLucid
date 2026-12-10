using ArchLucid.Core.Configuration;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Tenancy;

using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;

namespace ArchLucid.Persistence.Connections;

public sealed class SecureNowProductLineSqlConnectionFactory(
    ISqlConnectionFactory tenantSqlConnectionFactory,
    ITenantSecureNowCatalogDatabaseResolver secureNowResolver,
    ITenantDatabaseResolver tenantDatabaseResolver,
    ISystemSqlConnectionFactory systemSqlConnectionFactory,
    IScopeContextProvider scopeProvider,
    IOptionsMonitor<SqlTopologyOptions> topologyOptions,
    bool enforceServerCertificateTrust = false) : ISecureNowProductLineSqlConnectionFactory
{
    private readonly ITenantDatabaseResolver _tenantDatabaseResolver =
        tenantDatabaseResolver ?? throw new ArgumentNullException(nameof(tenantDatabaseResolver));

    private readonly ISystemSqlConnectionFactory _systemSqlConnectionFactory =
        systemSqlConnectionFactory ?? throw new ArgumentNullException(nameof(systemSqlConnectionFactory));

    public async Task<SqlConnection> CreateOpenConnectionAsync(CancellationToken ct)
    {
        SqlTopologyOptions snapshot = topologyOptions.CurrentValue;

        if (!snapshot.PhysicalProductLineCatalogSplitEnabled)
            return await tenantSqlConnectionFactory.CreateOpenConnectionAsync(ct).ConfigureAwait(false);

        ScopeContext scope = scopeProvider.GetCurrentScope();
        Guid tenantId = scope.TenantId;

        if (tenantId == Guid.Empty)
        {
            throw new TenantIsolationException(
                "SecureNow product-line SQL requires an active tenant scope when physical catalog split is enabled.");
        }

        string connectionString = await secureNowResolver
            .ResolveSecureNowCatalogConnectionStringAsync(tenantId, ct)
            .ConfigureAwait(false);

        string tenantConnectionString = await _tenantDatabaseResolver
            .ResolveTenantConnectionStringAsync(tenantId, ct)
            .ConfigureAwait(false);

        SqlCatalogRoutingGuard.RequireSecureNowProductLineCatalog(
            connectionString,
            tenantConnectionString,
            _systemSqlConnectionFactory.SystemConnectionString);

        SqlConnectionFactory factory = new(connectionString, enforceServerCertificateTrust);

        return await factory.CreateOpenConnectionAsync(ct).ConfigureAwait(false);
    }
}
using ArchLucid.Core.Configuration;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Tenancy;

using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;

namespace ArchLucid.Persistence.Connections;

public sealed class SecureNowProductLineSqlConnectionFactory(
    ISqlConnectionFactory tenantSqlConnectionFactory,
    ITenantSecureNowCatalogDatabaseResolver secureNowResolver,
    IScopeContextProvider scopeProvider,
    IOptionsMonitor<SqlTopologyOptions> topologyOptions,
    bool enforceServerCertificateTrust = false) : ISecureNowProductLineSqlConnectionFactory
{
    public async Task<SqlConnection> CreateOpenConnectionAsync(CancellationToken ct)
    {
        SqlTopologyOptions snapshot = topologyOptions.CurrentValue;

        if (!snapshot.PhysicalProductLineCatalogSplitEnabled)
            return await tenantSqlConnectionFactory.CreateOpenConnectionAsync(ct).ConfigureAwait(false);

        ScopeContext scope = scopeProvider.GetCurrentScope();
        Guid tenantId = scope.TenantId;

        if (tenantId == Guid.Empty)
            throw new TenantIsolationException(
                "SecureNow product-line SQL requires an active tenant scope when physical catalog split is enabled.");

        string connectionString = await secureNowResolver
            .ResolveSecureNowCatalogConnectionStringAsync(tenantId, ct)
            .ConfigureAwait(false);

        SqlConnectionFactory factory = new(connectionString, enforceServerCertificateTrust);

        return await factory.CreateOpenConnectionAsync(ct).ConfigureAwait(false);
    }
}
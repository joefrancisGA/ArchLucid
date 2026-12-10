using ArchLucid.Core.Configuration;
using ArchLucid.Core.Tenancy;

using Microsoft.Extensions.Options;

namespace ArchLucid.Persistence.Tenancy;

public sealed class SecureNowTenantCatalogConnectionResolver(IOptionsMonitor<SqlTopologyOptions> topologyOptions)
    : ISecureNowTenantCatalogConnectionResolver
{
    private readonly IOptionsMonitor<SqlTopologyOptions> _topologyOptions =
        topologyOptions ?? throw new ArgumentNullException(nameof(topologyOptions));

    public string? TryResolveSecureNowCatalogConnectionString(Guid tenantId)
    {
        SqlTopologyOptions snapshot = _topologyOptions.CurrentValue;

        if (!snapshot.SecureNowPerTenantCatalogCutoverEnabled)
            return null;

        if (snapshot.Mode != SqlTopologyMode.SystemWithPerTenantCatalogs)
            return null;

        string? template = snapshot.SecureNowCatalogConnectionStringTemplate?.Trim();

        if (string.IsNullOrWhiteSpace(template))
            return null;

        string logicalName = TenantDatabaseNaming.SecureNowSqlLogicalNameForTenant(tenantId);

        return SqlTenantCatalogConnectionStringFactory.FromTemplate(template, logicalName);
    }
}
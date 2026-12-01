using ArchLucid.Core.Configuration;
using ArchLucid.Core.Tenancy;
using ArchLucid.Persistence.Connections;

using Microsoft.Extensions.Options;

namespace ArchLucid.Persistence.Tenancy;

/// <summary>
/// Validates tenant catalog targets at resolution as well as at HTTP/repository opens. Privileged
/// analytics and lifecycle workers which open resolved strings directly must use the same boundary.
/// </summary>
public sealed class CatalogGuardedTenantDatabaseResolver(
    ITenantDatabaseResolver inner,
    ISystemSqlConnectionFactory systemFactory,
    IOptionsMonitor<SqlTopologyOptions> topology) : ITenantDatabaseResolver
{
    private readonly ITenantDatabaseResolver _inner = inner ?? throw new ArgumentNullException(nameof(inner));
    private readonly ISystemSqlConnectionFactory _systemFactory = systemFactory ?? throw new ArgumentNullException(nameof(systemFactory));
    private readonly IOptionsMonitor<SqlTopologyOptions> _topology = topology ?? throw new ArgumentNullException(nameof(topology));

    public async Task<string> ResolveTenantConnectionStringAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        bool requiresProductCatalog = _topology.CurrentValue.Mode == SqlTopologyMode.SystemWithPerTenantCatalogs;
        string resolved = await _inner.ResolveTenantConnectionStringAsync(tenantId, cancellationToken).ConfigureAwait(false);
        if (requiresProductCatalog)
            SqlCatalogRoutingGuard.RequireTenantProductCatalog(resolved, _systemFactory.SystemConnectionString);

        return resolved;
    }

    public async Task<string?> TryResolveReadOnlyConnectionStringAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        bool requiresProductCatalog = _topology.CurrentValue.Mode == SqlTopologyMode.SystemWithPerTenantCatalogs;
        string? resolved = await _inner.TryResolveReadOnlyConnectionStringAsync(tenantId, cancellationToken).ConfigureAwait(false);
        if (requiresProductCatalog && resolved is not null)
            SqlCatalogRoutingGuard.RequireTenantProductCatalog(resolved, _systemFactory.SystemConnectionString);

        return resolved;
    }

    public void InvalidateCachedTenantConnectionString(Guid tenantId) =>
        _inner.InvalidateCachedTenantConnectionString(tenantId);
}

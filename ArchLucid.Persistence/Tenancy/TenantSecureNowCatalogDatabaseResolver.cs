using ArchLucid.Core.Configuration;
using ArchLucid.Core.Tenancy;
using ArchLucid.Persistence.Data.Infrastructure;

using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace ArchLucid.Persistence.Tenancy;

public sealed class TenantSecureNowCatalogDatabaseResolver : ITenantSecureNowCatalogDatabaseResolver
{
    private const string CacheKeyPrefix = "ArchLucid:TenantSecureNowSqlCs:";

    private readonly ITenantDatabaseBindingRepository _bindings;
    private readonly IMemoryCache _cache;
    private readonly IOptionsMonitor<SqlTopologyOptions> _topologyOptions;
    private readonly bool _enforceServerCertificateTrust;

    public TenantSecureNowCatalogDatabaseResolver(
        ITenantDatabaseBindingRepository bindings,
        IMemoryCache cache,
        IOptionsMonitor<SqlTopologyOptions> topologyOptions,
        bool enforceServerCertificateTrust = false)
    {
        _bindings = bindings ?? throw new ArgumentNullException(nameof(bindings));
        _cache = cache ?? throw new ArgumentNullException(nameof(cache));
        _topologyOptions = topologyOptions ?? throw new ArgumentNullException(nameof(topologyOptions));
        _enforceServerCertificateTrust = enforceServerCertificateTrust;
    }

    public async Task<string> ResolveSecureNowCatalogConnectionStringAsync(
        Guid tenantId,
        CancellationToken cancellationToken)
    {
        SqlTopologyOptions snapshot = _topologyOptions.CurrentValue;

        if (!snapshot.PhysicalProductLineCatalogSplitEnabled)
            throw new InvalidOperationException(
                "SecureNow catalog resolution requires ArchLucid:SqlTopology:PhysicalProductLineCatalogSplitEnabled=true.");

        if (snapshot.Mode != SqlTopologyMode.SystemWithPerTenantCatalogs)
            throw new InvalidOperationException(
                "SecureNow catalog split requires SqlTopology:Mode=SystemWithPerTenantCatalogs.");

        if (tenantId == Guid.Empty)
            throw new TenantIsolationException("A tenant scope is required to open the SecureNow product-line catalog.");

        string? template = snapshot.SecureNowTenantCatalogConnectionStringTemplate?.Trim();

        if (string.IsNullOrEmpty(template))
            throw new InvalidOperationException(
                "ArchLucid:SqlTopology:SecureNowTenantCatalogConnectionStringTemplate is required when physical catalog split is enabled.");

        string cacheKey = CacheKeyPrefix + tenantId.ToString("D");

        if (_cache.TryGetValue(cacheKey, out string? cached) && !string.IsNullOrWhiteSpace(cached))
            return cached;

        TenantDatabaseBindingRecord row = await RequireActiveBindingAsync(tenantId, cancellationToken);
        string suffix = string.IsNullOrWhiteSpace(snapshot.SecureNowLogicalDatabaseSuffix)
            ? "_SecureNow"
            : snapshot.SecureNowLogicalDatabaseSuffix.Trim();
        string logicalName = row.SqlLogicalDatabaseName.Trim() + suffix;
        string resolved = SqlTenantCatalogConnectionStringFactory.FromTemplate(template, logicalName);

        int seconds = Math.Clamp(snapshot.TenantBindingCacheSeconds, 1, 600);
        _cache.Set(cacheKey, resolved, TimeSpan.FromSeconds(seconds));

        return resolved;
    }

    private async Task<TenantDatabaseBindingRecord> RequireActiveBindingAsync(
        Guid tenantId,
        CancellationToken cancellationToken)
    {
        TenantDatabaseBindingRecord? row =
            await _bindings.GetByTenantIdAsync(tenantId, cancellationToken);

        if (row is null || row.ProvisioningState != TenantDatabaseProvisioningState.Active)
            throw new TenantIsolationException(
                $"Tenant {tenantId:D} does not have an active catalog binding for SecureNow SQL routing.");

        return row;
    }
}
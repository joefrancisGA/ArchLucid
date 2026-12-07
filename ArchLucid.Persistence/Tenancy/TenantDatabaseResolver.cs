using ArchLucid.Core.Configuration;
using ArchLucid.Core.Tenancy;
using ArchLucid.Persistence.Data.Infrastructure;

using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace ArchLucid.Persistence.Tenancy;

public sealed class TenantDatabaseResolver : ITenantDatabaseResolver
{
    private const string CacheKeyPrefix = "ArchLucid:TenantSqlCs:";
    private const string ReadOnlyCacheKeyPrefix = "ArchLucid:TenantSqlReadCs:";

    private sealed record CachedConnectionString(string Template, string LogicalDatabaseName, string Value);

    private readonly ITenantDatabaseBindingRepository _bindings;
    private readonly IMemoryCache _cache;
    private readonly string _singleCatalogConnectionString;
    private readonly IOptionsMonitor<SqlTopologyOptions> _topologyOptions;
    private readonly IOptionsMonitor<ArchLucidPersistenceOptions> _persistenceOptions;
    private readonly bool _enforceServerCertificateTrust;

    public TenantDatabaseResolver(
        ITenantDatabaseBindingRepository bindings,
        IMemoryCache cache,
        IOptionsMonitor<SqlTopologyOptions> topologyOptions,
        IOptionsMonitor<ArchLucidPersistenceOptions> persistenceOptions,
        string singleCatalogConnectionString,
        bool enforceServerCertificateTrust = false)
    {
        _bindings = bindings ?? throw new ArgumentNullException(nameof(bindings));
        _cache = cache ?? throw new ArgumentNullException(nameof(cache));
        _topologyOptions = topologyOptions ?? throw new ArgumentNullException(nameof(topologyOptions));
        _persistenceOptions = persistenceOptions ?? throw new ArgumentNullException(nameof(persistenceOptions));
        ArgumentException.ThrowIfNullOrWhiteSpace(singleCatalogConnectionString);
        _singleCatalogConnectionString = SqlConnectionStringSecurity.EnsureSqlClientEncryptMandatory(
            singleCatalogConnectionString,
            enforceServerCertificateTrust);
        _enforceServerCertificateTrust = enforceServerCertificateTrust;
    }

    public void InvalidateCachedTenantConnectionString(Guid tenantId)
    {
        string key = tenantId.ToString("D");
        _cache.Remove(CacheKeyPrefix + key);
        _cache.Remove(ReadOnlyCacheKeyPrefix + key);
    }

    public async Task<string> ResolveTenantConnectionStringAsync(
        Guid tenantId,
        CancellationToken cancellationToken)
    {
        SqlTopologyOptions snapshot = _topologyOptions.CurrentValue;

        if (snapshot.Mode == SqlTopologyMode.SingleCatalog)
            return _singleCatalogConnectionString;

        RequireProductTenant(tenantId);
        string cacheKey = CacheKeyPrefix + tenantId.ToString("D");
        string? template = snapshot.TenantCatalogConnectionStringTemplate?.Trim();

        // Fail closed before cache reuse so a cleared/null template cannot keep serving a prior hit.
        if (string.IsNullOrEmpty(template))
            throw new InvalidOperationException(
                "ArchLucid:SqlTopology:TenantCatalogConnectionStringTemplate is required when SqlTopology:Mode is SystemWithPerTenantCatalogs.");

        if (await TryGetValidatedCachedAsync(cacheKey, template, tenantId, cancellationToken) is { } cachedHit)
            return cachedHit;

        TenantDatabaseBindingRecord row = await RequireActiveBindingAsync(tenantId, cancellationToken);

        string resolved = SqlTenantCatalogConnectionStringFactory.FromTemplate(template, row.SqlLogicalDatabaseName);

        int seconds = Math.Clamp(snapshot.TenantBindingCacheSeconds, 1, 600);
        _cache.Set(
            cacheKey,
            new CachedConnectionString(template, row.SqlLogicalDatabaseName, resolved),
            TimeSpan.FromSeconds(seconds));

        return resolved;
    }

    public async Task<string?> TryResolveReadOnlyConnectionStringAsync(
        Guid tenantId,
        CancellationToken cancellationToken)
    {
        string? template = _persistenceOptions.CurrentValue.ReadOnlyConnectionStringTemplate?.Trim();

        if (string.IsNullOrEmpty(template))
            return null;

        SqlTopologyOptions snapshot = _topologyOptions.CurrentValue;

        if (snapshot.Mode == SqlTopologyMode.SingleCatalog)
            return SqlConnectionStringSecurity.EnsureSqlClientEncryptMandatory(
                template,
                _enforceServerCertificateTrust);

        RequireProductTenant(tenantId);
        string cacheKey = ReadOnlyCacheKeyPrefix + tenantId.ToString("D");

        // Catalog template is the per-tenant topology gate even for read-only opens; check before cache.
        if (string.IsNullOrWhiteSpace(snapshot.TenantCatalogConnectionStringTemplate))
            throw new InvalidOperationException(
                "ArchLucid:SqlTopology:TenantCatalogConnectionStringTemplate is required when SqlTopology:Mode is SystemWithPerTenantCatalogs.");

        if (await TryGetValidatedCachedAsync(cacheKey, template, tenantId, cancellationToken) is { } cachedHit)
            return cachedHit;

        TenantDatabaseBindingRecord row = await RequireActiveBindingAsync(tenantId, cancellationToken);

        string resolved = SqlTenantCatalogConnectionStringFactory.FromTemplate(template, row.SqlLogicalDatabaseName);
        int seconds = Math.Clamp(snapshot.TenantBindingCacheSeconds, 1, 600);
        _cache.Set(
            cacheKey,
            new CachedConnectionString(template, row.SqlLogicalDatabaseName, resolved),
            TimeSpan.FromSeconds(seconds));

        return resolved;
    }

    private async Task<string?> TryGetValidatedCachedAsync(
        string cacheKey,
        string? template,
        Guid tenantId,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(template))
            return null;

        if (!_cache.TryGetValue(cacheKey, out CachedConnectionString? cached)
            || cached is null
            || cached.Template != template)
            return null;

        // Re-check binding so Pending/Failed/renamed catalogs cannot keep serving a stale Active string.
        TenantDatabaseBindingRecord? row = await _bindings.GetByTenantIdAsync(tenantId, cancellationToken);

        if (row is null
            || row.TenantId != tenantId
            || row.ProvisioningState != TenantDatabaseProvisioningState.Active
            || string.IsNullOrWhiteSpace(row.SqlLogicalDatabaseName)
            || !string.Equals(row.SqlLogicalDatabaseName, cached.LogicalDatabaseName, StringComparison.OrdinalIgnoreCase))
        {
            _cache.Remove(cacheKey);
            return null;
        }

        return cached.Value;
    }

    private async Task<TenantDatabaseBindingRecord> RequireActiveBindingAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        TenantDatabaseBindingRecord? row = await _bindings.GetByTenantIdAsync(tenantId, cancellationToken);
        if (row is null || row.TenantId != tenantId || row.ProvisioningState != TenantDatabaseProvisioningState.Active ||
            string.IsNullOrWhiteSpace(row.SqlLogicalDatabaseName))
            throw new TenantIsolationException("Tenant SQL catalog binding is missing, inactive, or does not match the requested tenant.");

        return row;
    }

    private static void RequireProductTenant(Guid tenantId)
    {
        if (tenantId == Guid.Empty)
            throw new TenantIsolationException("Tenant SQL resolution requires an explicit tenant.");
    }
}

namespace ArchLucid.Core.Tenancy;

/// <summary>Resolves the SecureNow product-line SQL catalog for a tenant when physical split is enabled.</summary>
public interface ITenantSecureNowCatalogDatabaseResolver
{
    Task<string> ResolveSecureNowCatalogConnectionStringAsync(Guid tenantId, CancellationToken cancellationToken);
}
namespace ArchLucid.Core.Tenancy;

/// <summary>
///     Resolves the optional SecureNow product-line SQL catalog for a tenant when cutover is enabled.
/// </summary>
public interface ISecureNowTenantCatalogConnectionResolver
{
    /// <summary>
    ///     Returns a connection string when <c>SecureNowPerTenantCatalogCutoverEnabled</c> and template are configured;
    ///     otherwise <c>null</c> (unified tenant catalog owns operator tables).
    /// </summary>
    string? TryResolveSecureNowCatalogConnectionString(Guid tenantId);
}
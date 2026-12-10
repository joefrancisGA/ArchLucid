namespace ArchLucid.Core.Tenancy;

/// <summary>
///     Migrates and bootstraps a per-tenant SecureNow product-line catalog (separate DbUp journal + consolidated DDL).
/// </summary>
public interface ISqlSecureNowCatalogProvisioner
{
    /// <summary>
    ///     No-op when cutover is disabled. Otherwise runs SecureNow-plane DbUp and <c>ArchLucid.SecureNow.sql</c> bootstrap.
    /// </summary>
    Task ProvisionSecureNowCatalogAsync(Guid tenantId, CancellationToken cancellationToken);
}
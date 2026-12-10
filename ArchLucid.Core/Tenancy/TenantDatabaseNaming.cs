namespace ArchLucid.Core.Tenancy;

public static class TenantDatabaseNaming
{
    /// <summary>
    ///     Deterministic logical database name for a tenant catalog.
    /// </summary>
    public static string SqlLogicalNameForTenant(Guid tenantId) => "archlucid_tenant_" + tenantId.ToString("N");

    /// <summary>
    ///     Deterministic logical database name for a SecureNow product-line catalog (TB-2401 phase 3).
    ///     Used only when <see cref="SqlTopologyOptions.SecureNowPerTenantCatalogCutoverEnabled" /> is true.
    /// </summary>
    public static string SecureNowSqlLogicalNameForTenant(Guid tenantId) =>
        "archlucid_securenow_tenant_" + tenantId.ToString("N");
}

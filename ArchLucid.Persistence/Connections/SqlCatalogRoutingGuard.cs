using ArchLucid.Core.Tenancy;

using Microsoft.Data.SqlClient;

namespace ArchLucid.Persistence.Connections;

/// <summary>Compares SQL connection strings by logical catalog (<c>Initial Catalog</c>) for tenant isolation guards.</summary>
internal static class SqlCatalogRoutingGuard
{
    internal static bool TargetsSameCatalog(string leftConnectionString, string rightConnectionString)
    {
        if (string.IsNullOrWhiteSpace(leftConnectionString) || string.IsNullOrWhiteSpace(rightConnectionString))
            return false;

        if (!TryGetInitialCatalog(leftConnectionString, out string leftCatalog))
            return false;

        if (!TryGetInitialCatalog(rightConnectionString, out string rightCatalog))
            return false;

        return string.Equals(leftCatalog, rightCatalog, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Rejects absent or ambiguous catalog identity before a tenant-plane connection is opened.</summary>
    internal static void RequireTenantProductCatalog(string tenantConnectionString, string systemConnectionString)
    {
        if (string.IsNullOrWhiteSpace(tenantConnectionString) || string.IsNullOrWhiteSpace(systemConnectionString) ||
            !TryGetInitialCatalog(tenantConnectionString, out string tenantCatalog) ||
            !TryGetInitialCatalog(systemConnectionString, out string systemCatalog))
            throw new TenantIsolationException("Tenant SQL routing requires explicit product and control-plane catalogs.");

        if (string.Equals(tenantCatalog, systemCatalog, StringComparison.OrdinalIgnoreCase))
            throw new TenantIsolationException("Tenant-scoped SQL resolved to the control-plane catalog; refusing to open.");
    }

    /// <summary>SecureNow product-line catalog must not alias control-plane or architecture tenant catalogs.</summary>
    internal static void RequireSecureNowProductLineCatalog(
        string secureNowConnectionString,
        string tenantArchitectureConnectionString,
        string systemConnectionString)
    {
        if (string.IsNullOrWhiteSpace(secureNowConnectionString)
            || !TryGetInitialCatalog(secureNowConnectionString, out string secureNowCatalog))
        {
            throw new TenantIsolationException("SecureNow product-line SQL requires an explicit catalog.");
        }

        if (!string.IsNullOrWhiteSpace(systemConnectionString)
            && TryGetInitialCatalog(systemConnectionString, out string systemCatalog)
            && string.Equals(secureNowCatalog, systemCatalog, StringComparison.OrdinalIgnoreCase))
        {
            throw new TenantIsolationException(
                "SecureNow product-line SQL resolved to the control-plane catalog; refusing to open.");
        }

        if (!string.IsNullOrWhiteSpace(tenantArchitectureConnectionString)
            && TryGetInitialCatalog(tenantArchitectureConnectionString, out string tenantCatalog)
            && string.Equals(secureNowCatalog, tenantCatalog, StringComparison.OrdinalIgnoreCase))
        {
            throw new TenantIsolationException(
                "SecureNow product-line SQL resolved to the architecture tenant catalog; refusing to open.");
        }
    }

    private static bool TryGetInitialCatalog(string connectionString, out string initialCatalog)
    {
        initialCatalog = string.Empty;

        try
        {
            SqlConnectionStringBuilder builder = new(connectionString);
            string? catalog = builder.InitialCatalog?.Trim();

            if (string.IsNullOrWhiteSpace(catalog))
                return false;

            initialCatalog = catalog;
            return true;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }
}

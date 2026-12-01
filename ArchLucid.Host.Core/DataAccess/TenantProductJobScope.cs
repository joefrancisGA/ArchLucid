using ArchLucid.Core.Configuration;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Tenancy;

namespace ArchLucid.Host.Core.DataAccess;

/// <summary>Scope boundary shared by scheduled operations over a tenant product catalog.</summary>
internal static class TenantProductJobScope
{
    internal static void RequireExplicitTenant(SqlTopologyMode topology)
    {
        if (topology != SqlTopologyMode.SystemWithPerTenantCatalogs)
            return;

        // A host scope provider may resolve a nonempty development default without an explicit job selection.
        Guid tenantId = AmbientScopeContext.CurrentOverride?.TenantId ?? Guid.Empty;
        if (tenantId == Guid.Empty || tenantId == ScopeIds.DefaultTenant)
            throw new TenantIsolationException("The product job requires an explicit tenant job scope in per-tenant SQL topology.");
    }
}

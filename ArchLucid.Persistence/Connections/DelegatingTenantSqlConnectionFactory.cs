using ArchLucid.Core.Configuration;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Tenancy;

using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;

namespace ArchLucid.Persistence.Connections;

/// <summary>Opens product SQL without allowing missing tenant scope to fall back to the system plane.</summary>
public sealed class DelegatingTenantSqlConnectionFactory(
    ISqlConnectionFactory inner,
    IScopeContextProvider scopeProvider,
    IOptionsMonitor<SqlTopologyOptions> topology) : ITenantSqlConnectionFactory
{
    public Task<SqlConnection> CreateOpenConnectionAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (topology.CurrentValue.Mode == SqlTopologyMode.SystemWithPerTenantCatalogs &&
            scopeProvider.GetCurrentScope().TenantId == Guid.Empty)
            throw new TenantIsolationException("A tenant must be selected before opening product SQL.");

        return inner.CreateOpenConnectionAsync(cancellationToken);
    }
}

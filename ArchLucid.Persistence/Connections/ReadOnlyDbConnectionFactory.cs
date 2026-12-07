using ArchLucid.Core.Configuration;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Tenancy;
using ArchLucid.Persistence.Data.Infrastructure;

using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using Polly;

namespace ArchLucid.Persistence.Connections;

/// <summary>
///     Resolves optional read-scale-out connections from <see cref="ArchLucidPersistenceOptions.ReadOnlyConnectionStringTemplate" />
///     with the same tenant binding semantics as <see cref="ScopedRoutingSqlConnectionFactory" />.
/// </summary>
public sealed class ReadOnlyDbConnectionFactory : IReadOnlyDbConnectionFactory
{
    private readonly IOptionsMonitor<ArchLucidPersistenceOptions> _persistenceOptions;
    private readonly IOptionsMonitor<SqlTopologyOptions> _topologyOptions;
    private readonly ITenantDatabaseResolver _tenantDatabaseResolver;
    private readonly IScopeContextProvider _scopeContextProvider;
    private readonly ISqlConnectionFactory _primaryFactory;
    private readonly ISystemSqlConnectionFactory _systemFactory;
    private readonly ResiliencePipeline _openRetryPipeline;
    private readonly bool _enforceServerCertificateTrust;

    public ReadOnlyDbConnectionFactory(
        ISqlConnectionFactory primaryFactory,
        ISystemSqlConnectionFactory systemFactory,
        ITenantDatabaseResolver tenantDatabaseResolver,
        IScopeContextProvider scopeContextProvider,
        IOptionsMonitor<ArchLucidPersistenceOptions> persistenceOptions,
        IOptionsMonitor<SqlTopologyOptions> topologyOptions,
        IOptions<SqlOpenResilienceOptions> sqlOpenResilienceOptions,
        ILogger<ReadOnlyDbConnectionFactory> logger,
        bool enforceServerCertificateTrust = false)
    {
        _primaryFactory = primaryFactory ?? throw new ArgumentNullException(nameof(primaryFactory));
        _systemFactory = systemFactory ?? throw new ArgumentNullException(nameof(systemFactory));
        _tenantDatabaseResolver =
            tenantDatabaseResolver ?? throw new ArgumentNullException(nameof(tenantDatabaseResolver));
        _scopeContextProvider = scopeContextProvider ?? throw new ArgumentNullException(nameof(scopeContextProvider));
        _persistenceOptions = persistenceOptions ?? throw new ArgumentNullException(nameof(persistenceOptions));
        _topologyOptions = topologyOptions ?? throw new ArgumentNullException(nameof(topologyOptions));

        ArgumentNullException.ThrowIfNull(sqlOpenResilienceOptions);
        ArgumentNullException.ThrowIfNull(logger);

        SqlOpenResilienceOptions opts = sqlOpenResilienceOptions.Value;

        _openRetryPipeline = SqlOpenResilienceDefaults.BuildSqlOpenRetryPipeline(
            logger,
            opts.MaxRetryAttempts,
            TimeSpan.FromMilliseconds(opts.BaseDelayMilliseconds));
        _enforceServerCertificateTrust = enforceServerCertificateTrust;
    }

    /// <inheritdoc />
    public async Task<SqlConnection> CreateOpenConnectionAsync(CancellationToken cancellationToken)
    {
        string? readOnlyConnectionString = await ResolveReadOnlyConnectionStringAsync(cancellationToken);

        if (string.IsNullOrEmpty(readOnlyConnectionString))
            return await _primaryFactory.CreateOpenConnectionAsync(cancellationToken);

        return await _openRetryPipeline.ExecuteAsync(
            innerCt => SqlConnectionOpen.OpenAsync(new SqlConnection(readOnlyConnectionString), innerCt),
            cancellationToken);
    }

    private async Task<string?> ResolveReadOnlyConnectionStringAsync(CancellationToken cancellationToken)
    {
        ArchLucidPersistenceOptions persistence = _persistenceOptions.CurrentValue;
        string? template = persistence.ReadOnlyConnectionStringTemplate?.Trim();

        if (string.IsNullOrEmpty(template))
            return null;

        SqlTopologyOptions topology = _topologyOptions.CurrentValue;

        if (topology.Mode == SqlTopologyMode.SingleCatalog)
            return SqlConnectionStringSecurity.EnsureSqlClientEncryptMandatory(
                template,
                _enforceServerCertificateTrust);

        Guid tenantId = _scopeContextProvider.GetCurrentScope().TenantId;

        // Per-tenant topology: empty scope must not fall through to primary/system catalog reads.
        if (tenantId == Guid.Empty)
            throw new TenantIsolationException("Read-only SQL routing requires an explicit tenant.");

        string? candidate = await _tenantDatabaseResolver.TryResolveReadOnlyConnectionStringAsync(tenantId, cancellationToken);
        if (candidate is not null)
            SqlCatalogRoutingGuard.RequireTenantProductCatalog(candidate, _systemFactory.SystemConnectionString);

        return candidate;
    }
}

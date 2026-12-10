using ArchLucid.Core.Configuration;
using ArchLucid.Core.Tenancy;
using ArchLucid.Persistence.Connections;
using ArchLucid.Persistence.Data.Infrastructure;
using ArchLucid.Persistence.Sql;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ArchLucid.Persistence.Tenancy;

/// <summary>SecureNow-plane DbUp + <c>ArchLucid.SecureNow.sql</c> bootstrap for a tenant catalog.</summary>
public sealed class SqlSecureNowCatalogProvisioner(
    ISecureNowTenantCatalogConnectionResolver connectionResolver,
    IOptionsMonitor<SqlTopologyOptions> topologyOptions,
    IOptionsMonitor<ArchLucidPersistenceOptions> persistenceOptions,
    ILogger<SqlSecureNowCatalogProvisioner> logger) : ISqlSecureNowCatalogProvisioner
{
    private readonly ISecureNowTenantCatalogConnectionResolver _connectionResolver =
        connectionResolver ?? throw new ArgumentNullException(nameof(connectionResolver));

    private readonly IOptionsMonitor<SqlTopologyOptions> _topologyOptions =
        topologyOptions ?? throw new ArgumentNullException(nameof(topologyOptions));

    private readonly IOptionsMonitor<ArchLucidPersistenceOptions> _persistenceOptions =
        persistenceOptions ?? throw new ArgumentNullException(nameof(persistenceOptions));

    private readonly ILogger<SqlSecureNowCatalogProvisioner> _logger =
        logger ?? throw new ArgumentNullException(nameof(logger));

    public async Task ProvisionSecureNowCatalogAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        SqlTopologyOptions snapshot = _topologyOptions.CurrentValue;

        if (!snapshot.SecureNowPerTenantCatalogCutoverEnabled)
            return;

        string? connectionString = _connectionResolver.TryResolveSecureNowCatalogConnectionString(tenantId);

        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException(
                "SecureNowPerTenantCatalogCutoverEnabled requires ArchLucid:SqlTopology:SecureNowCatalogConnectionStringTemplate.");

        if (_logger.IsEnabled(LogLevel.Information))
            _logger.LogInformation(
                "Provisioning SecureNow catalog for tenant {TenantId} ({Database}).",
                tenantId,
                TenantDatabaseNaming.SecureNowSqlLogicalNameForTenant(tenantId));

        await Task.Run(() => DatabaseMigrator.RunSecureNow(connectionString), cancellationToken)
            .ConfigureAwait(false);

        string scriptPath = PersistenceScriptPaths.ResolveSecureNowScriptPath();

        if (!File.Exists(scriptPath))
            throw new InvalidOperationException($"SecureNow consolidated DDL not found at {scriptPath}.");

        ArchLucidPersistenceOptions persistence = _persistenceOptions.CurrentValue;
        int timeoutSeconds = persistence.DefaultSqlCommandTimeoutSeconds > 0
            ? persistence.DefaultSqlCommandTimeoutSeconds
            : SqlCommandTimeouts.ExtendedSeconds;

        SqlConnectionFactory connectionFactory = new(connectionString);
        SqlSchemaBootstrapper bootstrapper = new(connectionFactory, scriptPath, timeoutSeconds);

        using CancellationTokenSource bootstrapCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        bootstrapCts.CancelAfter(TimeSpan.FromSeconds(timeoutSeconds));

        await bootstrapper.EnsureSchemaAsync(bootstrapCts.Token).ConfigureAwait(false);

        if (_logger.IsEnabled(LogLevel.Information))
            _logger.LogInformation("SecureNow catalog provisioning completed for tenant {TenantId}.", tenantId);
    }
}
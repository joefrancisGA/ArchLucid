using ArchLucid.Core.Configuration;
using ArchLucid.Persistence.Connections;
using ArchLucid.Persistence.Data.Infrastructure;
using ArchLucid.Persistence.Sql;

using Microsoft.Extensions.Logging;

namespace ArchLucid.Persistence.Tenancy;

public sealed partial class SqlTenantSqlCatalogProvisioner
{
    private async Task ProvisionSecureNowProductLineCatalogIfEnabledAsync(
        SqlTopologyOptions snapshot,
        string architectureLogicalDatabaseName,
        Guid tenantId,
        CancellationToken cancellationToken)
    {
        if (!snapshot.PhysicalProductLineCatalogSplitEnabled)
            return;

        cancellationToken.ThrowIfCancellationRequested();

        string? template = snapshot.SecureNowTenantCatalogConnectionStringTemplate?.Trim();

        if (string.IsNullOrEmpty(template))
            throw new InvalidOperationException(
                "ArchLucid:SqlTopology:SecureNowTenantCatalogConnectionStringTemplate is required when physical catalog split is enabled.");

        string suffix = string.IsNullOrWhiteSpace(snapshot.SecureNowLogicalDatabaseSuffix)
            ? "_SecureNow"
            : snapshot.SecureNowLogicalDatabaseSuffix.Trim();
        string secureNowLogicalName = architectureLogicalDatabaseName.Trim() + suffix;
        string secureNowConnectionString = SqlTenantCatalogConnectionStringFactory.FromTemplate(template, secureNowLogicalName);

        await SqlTenantCatalogAdminCommands.EnsureCatalogExistsAsync(secureNowConnectionString, cancellationToken)
            .ConfigureAwait(false);

        string scriptPath = PersistenceScriptPaths.ResolveSecureNowProductLineScriptPath();
        SqlSchemaBootstrapper bootstrapper = new(
            new SqlConnectionFactory(secureNowConnectionString),
            scriptPath,
            SqlCommandTimeouts.ExtendedSeconds);

        await bootstrapper.EnsureSchemaAsync(cancellationToken).ConfigureAwait(false);

        if (DatabaseMigrator.IsTenantUpgradeRequired(secureNowConnectionString))
            DatabaseMigrator.RunSecureNowProductLineCatalog(secureNowConnectionString);
        else if (_logger.IsEnabled(LogLevel.Information))
            _logger.LogInformation(
                "Skipping RunSecureNowProductLineCatalog for tenant {TenantId}; SecureNow catalog schema is current ({Database}).",
                tenantId,
                secureNowLogicalName);
    }
}
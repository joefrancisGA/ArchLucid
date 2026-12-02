using ArchLucid.Core.Configuration;
using ArchLucid.Host.Core.Configuration;
using ArchLucid.Persistence.Connections;

using Microsoft.AspNetCore.Hosting;
using Microsoft.Data.SqlClient;

namespace ArchLucid.Host.Core.Startup.Validation.Rules;

internal static class SqlFailoverRules
{
    /// <summary>
    ///     When <see cref="SqlServerOptions.FailoverGroupListenerFqdn" /> is set in Production, the primary SQL
    ///     connection string must use that listener as its server hostname so geo-failover routes writes automatically.
    /// </summary>
    public static void Collect(
        IConfiguration configuration,
        IWebHostEnvironment environment,
        ArchLucidOptions archLucidOptions,
        List<string> errors)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentNullException.ThrowIfNull(environment);
        ArgumentNullException.ThrowIfNull(archLucidOptions);
        ArgumentNullException.ThrowIfNull(errors);

        if (!environment.IsProduction())
            return;

        if (!ArchLucidOptions.EffectiveIsSql(archLucidOptions.StorageProvider))
            return;

        SqlServerOptions sqlServerOptions =
            configuration.GetSection(SqlServerOptions.SectionName).Get<SqlServerOptions>() ?? new SqlServerOptions();

        string? listenerFqdn = sqlServerOptions.FailoverGroupListenerFqdn?.Trim();

        if (string.IsNullOrEmpty(listenerFqdn))
            return;

        string dataSource;
        try
        {
            string? connectionString = ArchLucidConfigurationBridge.ResolveSqlConnectionString(configuration);
            if (string.IsNullOrWhiteSpace(connectionString))
                return;

            dataSource = new SqlConnectionStringBuilder(connectionString).DataSource.Trim();
        }
        catch (ArgumentException)
        {
            errors.Add("ConnectionStrings:ArchLucid is not a valid SQL Server connection string for failover validation.");
            return;
        }

        ReadOnlySpan<char> host = dataSource.AsSpan();
        if (host.StartsWith("tcp:", StringComparison.OrdinalIgnoreCase))
            host = host[4..].TrimStart();

        int portSeparator = host.IndexOf(',');
        if (portSeparator >= 0)
            host = host[..portSeparator].TrimEnd();

        if (host.Equals(listenerFqdn, StringComparison.OrdinalIgnoreCase))
            return;

        errors.Add(
            "ConnectionStrings:ArchLucid must use the failover group listener FQDN "
            + $"'{listenerFqdn}' as its SQL server in Production so automatic geo-failover is transparent to the application.");
    }
}

using ArchLucid.Persistence.Data.Infrastructure;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace ArchLucid.Host.Core.Configuration;

/// <summary>
/// Resolves ArchLucid-first configuration (connection string, product section, auth section).
/// </summary>
public static class ArchLucidConfigurationBridge
{
    public const string ArchLucidSectionName = "ArchLucid";

    public const string ArchLucidAuthSectionName = "ArchLucidAuth";

    public const string PrimarySqlConnectionName = "ArchLucid";

    public const string SystemSqlConnectionName = "ArchLucidSystem";

    public const string ConditionalApprovalWriterSqlConnectionName = "ArchLucidConditionalApprovalWriter";

    /// <summary>
    ///     When true, connection factories force <c>TrustServerCertificate=False</c> (Production only).
    /// </summary>
    public static bool ShouldEnforceSqlServerCertificateTrust(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        string? environmentName = configuration[HostDefaults.EnvironmentKey];

        return string.Equals(environmentName, Environments.Production, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// SQL connection string: <c>ConnectionStrings:ArchLucid</c> only, normalized with mandatory TLS to SQL Server
    /// (<see cref="SqlConnectionStringSecurity.EnsureSqlClientEncryptMandatory" />).
    /// </summary>
    public static string? ResolveSqlConnectionString(
        IConfiguration configuration,
        bool enforceServerCertificateTrust = false)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        string? raw = configuration.GetConnectionString(PrimarySqlConnectionName);

        if (string.IsNullOrWhiteSpace(raw))
            return null;

        return SqlConnectionStringSecurity.EnsureSqlClientEncryptMandatory(raw, enforceServerCertificateTrust);
    }

    /// <summary>
    /// Optional system / control-plane catalog (<c>ConnectionStrings:ArchLucidSystem</c>) for database-per-tenant topology.
    /// </summary>
    public static string? ResolveSqlSystemConnectionString(
        IConfiguration configuration,
        bool enforceServerCertificateTrust = false)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        string? raw = configuration.GetConnectionString(SystemSqlConnectionName);

        if (string.IsNullOrWhiteSpace(raw))
            return null;

        return SqlConnectionStringSecurity.EnsureSqlClientEncryptMandatory(raw, enforceServerCertificateTrust);
    }

    /// <summary>
    /// Optional trusted writer catalog connection for FND-136 conditional approval history append.
    /// </summary>
    public static string? ResolveSqlConditionalApprovalWriterConnectionString(
        IConfiguration configuration,
        bool enforceServerCertificateTrust = false)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        string? raw = configuration.GetConnectionString(ConditionalApprovalWriterSqlConnectionName);

        if (string.IsNullOrWhiteSpace(raw))
            return null;

        return SqlConnectionStringSecurity.EnsureSqlClientEncryptMandatory(raw, enforceServerCertificateTrust);
    }

    /// <summary>
    /// Effective product options from <c>ArchLucid</c> section and flat <c>ArchLucid:StorageProvider</c>.
    /// </summary>
    public static ArchLucidOptions ResolveArchLucidOptions(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        ArchLucidOptions options =
            configuration.GetSection(ArchLucidSectionName).Get<ArchLucidOptions>() ?? new ArchLucidOptions();

        string? lucidStorage = configuration[$"{ArchLucidSectionName}:StorageProvider"]?.Trim();

        if (!string.IsNullOrEmpty(lucidStorage))

            options.StorageProvider = lucidStorage;

        return options;
    }

    /// <summary>Auth setting from <c>ArchLucidAuth:*</c> only.</summary>
    public static string? ResolveAuthConfigurationValue(IConfiguration configuration, string relativeKey)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        return configuration[$"{ArchLucidAuthSectionName}:{relativeKey}"]?.Trim();
    }
}

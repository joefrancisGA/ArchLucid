using System.Diagnostics.CodeAnalysis;

using ArchLucid.Core.Tenancy;
using ArchLucid.Core.Transactions;
using ArchLucid.Persistence.Connections;

using Dapper;

using Microsoft.Data.SqlClient;

namespace ArchLucid.Persistence.Tenancy;

/// <summary>
///     Tenant-catalog key/value settings (<c>dbo.TenantSettings</c>, migration 173). Must use
///     <see cref="ISqlConnectionFactory"/> (scoped tenant routing), not
///     <see cref="IBackgroundWorkerSqlConnectionFactory"/> (primary/system catalog) — otherwise
///     <c>SystemWithPerTenantCatalogs</c> hosts return SQL 208 / “Database Query Failed”.
/// </summary>
[ExcludeFromCodeCoverage(Justification = "SQL integration; covered via API integration tests.")]
public sealed class SqlTenantSettingsRepository(
    ISqlConnectionFactory connectionFactory,
    SqlResilientOperationExecutor sqlOperations) : ITenantSettingsRepository
{
    private readonly ISqlConnectionFactory _connectionFactory =
        connectionFactory ?? throw new ArgumentNullException(nameof(connectionFactory));

    private readonly SqlResilientOperationExecutor _sqlOperations =
        sqlOperations ?? throw new ArgumentNullException(nameof(sqlOperations));

    // MERGE must hold the key-range lock until the write completes: two requests may
    // otherwise both observe a missing (TenantId, SettingKey) and collide on the PK.
    internal const string UpsertSql = """
                                      MERGE dbo.TenantSettings WITH (HOLDLOCK) AS target
                                      USING (SELECT @TenantId AS TenantId, @SettingKey AS SettingKey) AS source
                                      ON target.TenantId = source.TenantId AND target.SettingKey = source.SettingKey
                                      WHEN MATCHED THEN
                                          UPDATE SET SettingValue = @SettingValue, UpdatedUtc = SYSUTCDATETIME()
                                      WHEN NOT MATCHED THEN
                                          INSERT (TenantId, SettingKey, SettingValue, UpdatedUtc)
                                          VALUES (@TenantId, @SettingKey, @SettingValue, SYSUTCDATETIME());
                                      """;

    public Task<string?> TryGetAsync(Guid tenantId, string settingKey, CancellationToken cancellationToken) =>
        _sqlOperations.ExecuteAsync(
            ct => TryGetCoreAsync(tenantId, settingKey, ct),
            cancellationToken);

    public Task UpsertAsync(Guid tenantId, string settingKey, string settingValue, CancellationToken cancellationToken) =>
        _sqlOperations.ExecuteAsync(
            ct => UpsertCoreAsync(tenantId, settingKey, settingValue, ct),
            cancellationToken);

    public Task DeleteAsync(Guid tenantId, string settingKey, CancellationToken cancellationToken) =>
        _sqlOperations.ExecuteAsync(
            ct => DeleteCoreAsync(tenantId, settingKey, ct),
            cancellationToken);

    public Task<TenantOperationalSafetySettingValues> ReadOperationalSafetySettingsAsync(
        Guid tenantId, string projectSettingKey, string? serviceSettingKey, CancellationToken ct)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(tenantId, Guid.Empty);
        string projectKey = RequireOperationalSafetyKey(projectSettingKey);
        string? serviceKey = serviceSettingKey is null ? null : RequireOperationalSafetyKey(serviceSettingKey);

        return _sqlOperations.ExecuteAsync(async innerCt =>
        {
            // One statement and a serializable range lock give the resolver a coherent pair, including missing rows.
            const string sql = """
                SELECT SettingKey, SettingValue
                FROM dbo.TenantSettings WITH (HOLDLOCK)
                WHERE TenantId = @TenantId AND (SettingKey = @ProjectKey OR SettingKey = @ServiceKey);
                """;
            await using SqlConnection connection = await _connectionFactory.CreateOpenConnectionAsync(innerCt);
            var rows = await connection.QueryAsync<(string Key, string Value)>(new CommandDefinition(sql,
                new { TenantId = tenantId, ProjectKey = projectKey, ServiceKey = serviceKey }, cancellationToken: innerCt));
            string? project = null, service = null;
            foreach (var (key, value) in rows)
            {
                if (string.Equals(key, projectKey, StringComparison.Ordinal))
                    project = value;
                else if (string.Equals(key, serviceKey, StringComparison.Ordinal))
                    service = value;
            }
            return new TenantOperationalSafetySettingValues(project, service);
        }, ct);
    }

    public async Task<bool> TryReplaceOperationalSafetySettingAsync(Guid tenantId, string settingKey, string? expected,
        string replacement, IArchLucidUnitOfWork work, CancellationToken ct)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(tenantId, Guid.Empty);
        string key = RequireOperationalSafetyKey(settingKey);
        TenantSettingsWriteGuard.EnsureSettingValueLength(replacement);
        if (!work.SupportsExternalTransaction)
            throw new InvalidOperationException("The operational safety setting requires a shared SQL transaction.");

        const string lockedRead = """
            SELECT SettingValue FROM dbo.TenantSettings WITH (UPDLOCK, HOLDLOCK)
            WHERE TenantId = @TenantId AND SettingKey = @SettingKey;
            """;
        string? current = await work.Connection.QuerySingleOrDefaultAsync<string>(new CommandDefinition(lockedRead,
            new { TenantId = tenantId, SettingKey = key }, work.Transaction, cancellationToken: ct));
        if (!string.Equals(current, expected, StringComparison.Ordinal))
            return false;

        await work.Connection.ExecuteAsync(new CommandDefinition(UpsertSql,
            new { TenantId = tenantId, SettingKey = key, SettingValue = replacement }, work.Transaction, cancellationToken: ct));
        return true;
    }

    private static string RequireOperationalSafetyKey(string key)
    {
        string normalized = TenantSettingKeyNormalizer.Normalize(key);
        string prefix = TenantSettingKeys.OperationalSafetyPolicyPrefix;
        if (!normalized.StartsWith(prefix, StringComparison.Ordinal)
            || normalized.Length != prefix.Length + 64
            || !normalized.AsSpan(prefix.Length).ToString().All(Uri.IsHexDigit))
            throw new ArgumentException("A reserved operational safety policy key is required.", nameof(key));

        return normalized;
    }

    private async Task<string?> TryGetCoreAsync(Guid tenantId, string settingKey, CancellationToken cancellationToken)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("tenantId is required.", nameof(tenantId));

        ArgumentException.ThrowIfNullOrWhiteSpace(settingKey);

        string normalizedKey = TenantSettingKeyNormalizer.Normalize(settingKey);

        const string sql = """
                             SELECT SettingValue
                             FROM dbo.TenantSettings
                             WHERE TenantId = @TenantId
                               AND SettingKey = @SettingKey;
                             """;

        await using SqlConnection connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        string? value = await connection.QuerySingleOrDefaultAsync<string>(
                new CommandDefinition(
                    sql,
                    new { TenantId = tenantId, SettingKey = normalizedKey },
                    cancellationToken: cancellationToken))
            .ConfigureAwait(false);

        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private async Task UpsertCoreAsync(
        Guid tenantId,
        string settingKey,
        string settingValue,
        CancellationToken cancellationToken)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("tenantId is required.", nameof(tenantId));

        ArgumentException.ThrowIfNullOrWhiteSpace(settingKey);
        ArgumentException.ThrowIfNullOrWhiteSpace(settingValue);

        string normalizedKey = TenantSettingKeyNormalizer.Normalize(settingKey);

        TenantSettingsWriteGuard.EnsureSettingValueLength(settingValue);

        await using SqlConnection connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        await connection.ExecuteAsync(
                new CommandDefinition(
                    UpsertSql,
                    new
                    {
                        TenantId = tenantId,
                        SettingKey = normalizedKey,
                        SettingValue = settingValue.Trim()
                    },
                    cancellationToken: cancellationToken))
            .ConfigureAwait(false);
    }

    private async Task DeleteCoreAsync(Guid tenantId, string settingKey, CancellationToken cancellationToken)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("tenantId is required.", nameof(tenantId));

        ArgumentException.ThrowIfNullOrWhiteSpace(settingKey);

        string normalizedKey = TenantSettingKeyNormalizer.Normalize(settingKey);

        const string sql = """
                             DELETE FROM dbo.TenantSettings
                             WHERE TenantId = @TenantId
                               AND SettingKey = @SettingKey;
                             """;

        await using SqlConnection connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        await connection.ExecuteAsync(
                new CommandDefinition(
                    sql,
                    new { TenantId = tenantId, SettingKey = normalizedKey },
                    cancellationToken: cancellationToken))
            .ConfigureAwait(false);
    }
}

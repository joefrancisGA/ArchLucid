using System.Data;

using ArchLucid.Persistence.Connections;
using ArchLucid.Persistence.Data.Infrastructure;

using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;

namespace ArchLucid.Host.Core.DataAccess;

/// <summary>
/// Bridges <see cref="IDbConnectionFactory"/> (Data-layer Dapper repos, health checks) to scoped
/// <see cref="ISqlConnectionFactory"/> (tenant routing and resilience) without making
/// <see cref="IDbConnectionFactory"/> itself scoped (hosted health checks resolve from the root provider).
/// </summary>
/// <remarks>
/// <see cref="CreateOpenConnectionAsync"/> opens one short DI scope only to resolve
/// <see cref="ISqlConnectionFactory"/>; the returned <see cref="SqlConnection"/> outlives that scope.
/// Callers must dispose the connection — always wrap results in
/// <c>await using SqlConnection connection = (SqlConnection)await factory.CreateOpenConnectionAsync(...)</c>
/// or an equivalent <c>using IDbConnection</c> block. Omitting disposal leaks pooled connections.
/// <see cref="CreateConnection"/> uses the configured catalog without tenant routing. It is reserved for explicit
/// legacy operational callers. Product maintenance uses <see cref="CreateOpenTenantConnectionAsync"/>.
/// When the scoped <see cref="ISqlConnectionFactory"/> is <see cref="ResilientSqlConnectionFactory"/>,
/// transient failures during open are retried and logged at Warning by <see cref="SqlOpenResilienceDefaults.BuildSqlOpenRetryPipeline"/>
/// (elapsed time and retry attempt count); connection strings are never written to logs.
/// </remarks>
public sealed class SqlScopedResolutionDbConnectionFactory(
    IServiceScopeFactory scopeFactory,
    string connectionString,
    IOptionsMonitor<SqlServerOptions> sqlServerOptions) : IDbConnectionFactory
{
    private readonly IServiceScopeFactory _scopeFactory =
        scopeFactory ?? throw new ArgumentNullException(nameof(scopeFactory));

    private readonly string _connectionString = SqlConnectionStringSecurity.EnsureSqlClientEncryptMandatory(
        connectionString ?? throw new ArgumentNullException(nameof(connectionString)));

    private readonly IOptionsMonitor<SqlServerOptions> _sqlServerOptions =
        sqlServerOptions ?? throw new ArgumentNullException(nameof(sqlServerOptions));

    /// <inheritdoc />
    public IDbConnection CreateConnection()
    {
        return new SqlConnection(ResolveConnectionStringWithCommandTimeout());
    }

    /// <inheritdoc />
    /// <remarks>Caller must dispose the returned connection (prefer <c>await using</c>).</remarks>
    public async Task<IDbConnection> CreateOpenConnectionAsync(CancellationToken cancellationToken = default)
    {
        await using AsyncServiceScope scope = _scopeFactory.CreateAsyncScope();
        ISqlConnectionFactory sql = scope.ServiceProvider.GetRequiredService<ISqlConnectionFactory>();
        SqlConnection connection = await sql.CreateOpenConnectionAsync(cancellationToken);

        return connection;
    }

    /// <inheritdoc />
    public async Task<IDbConnection> CreateOpenTenantConnectionAsync(CancellationToken cancellationToken = default)
    {
        await using AsyncServiceScope scope = _scopeFactory.CreateAsyncScope();
        ITenantSqlConnectionFactory sql = scope.ServiceProvider.GetRequiredService<ITenantSqlConnectionFactory>();
        return await sql.CreateOpenConnectionAsync(cancellationToken);
    }

    private string ResolveConnectionStringWithCommandTimeout()
    {
        int timeoutSeconds = _sqlServerOptions.CurrentValue.CommandTimeoutSeconds;

        if (timeoutSeconds <= 0)
            return _connectionString;

        SqlConnectionStringBuilder builder = new(_connectionString)
        {
            CommandTimeout = timeoutSeconds
        };

        return builder.ConnectionString;
    }
}

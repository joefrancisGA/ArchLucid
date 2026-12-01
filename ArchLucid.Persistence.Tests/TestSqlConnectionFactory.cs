using ArchLucid.Persistence.Connections;

using Microsoft.Data.SqlClient;

namespace ArchLucid.Persistence.Tests;

/// <summary>
///     Opens real <see cref="SqlConnection" /> instances for contract tests that need
///     <see cref="ISqlConnectionFactory" /> or <see cref="ITenantSqlConnectionFactory" />.
/// </summary>
public sealed class TestSqlConnectionFactory(string connectionString) : ISqlConnectionFactory, ITenantSqlConnectionFactory
{
    private readonly string _connectionString =
        connectionString ?? throw new ArgumentNullException(nameof(connectionString));

    /// <summary>ADO.NET connection string this factory opens (for composing repositories in integration tests).</summary>
    public string ConnectionString => _connectionString;

    /// <inheritdoc />
    public async Task<SqlConnection> CreateOpenConnectionAsync(CancellationToken ct)
    {
        SqlConnection connection = new(_connectionString);
        await connection.OpenAsync(ct);

        return connection;
    }
}

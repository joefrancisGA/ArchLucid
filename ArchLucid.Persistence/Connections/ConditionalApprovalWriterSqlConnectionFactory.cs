using Microsoft.Data.SqlClient;

namespace ArchLucid.Persistence.Connections;

/// <summary>Opens SQL connections for the trusted conditional-approval writer principal only.</summary>
public sealed class ConditionalApprovalWriterSqlConnectionFactory(string connectionString)
    : IConditionalApprovalWriterSqlConnectionFactory
{
    private readonly string _connectionString =
        string.IsNullOrWhiteSpace(connectionString)
            ? throw new ArgumentException("Connection string is required.", nameof(connectionString))
            : connectionString;

    public async Task<SqlConnection> CreateOpenConnectionAsync(CancellationToken ct)
    {
        SqlConnection connection = new(_connectionString);
        await connection.OpenAsync(ct);
        return connection;
    }
}
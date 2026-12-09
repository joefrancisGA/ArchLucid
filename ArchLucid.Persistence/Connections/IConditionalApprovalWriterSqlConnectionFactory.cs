using Microsoft.Data.SqlClient;

namespace ArchLucid.Persistence.Connections;

public interface IConditionalApprovalWriterSqlConnectionFactory
{
    Task<SqlConnection> CreateOpenConnectionAsync(CancellationToken ct);
}
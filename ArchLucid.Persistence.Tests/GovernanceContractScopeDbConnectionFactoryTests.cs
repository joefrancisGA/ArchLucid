using FluentAssertions;

using Microsoft.Data.SqlClient;

namespace ArchLucid.Persistence.Tests;

[Trait("Category", "Unit")]
public sealed class GovernanceContractScopeDbConnectionFactoryTests
{
    [Fact]
    public void CreateConnection_returns_sql_connection_with_encrypt_mandatory()
    {
        const string connectionString =
            "Server=localhost;Database=gov-test;User Id=app;Password=secret;Encrypt=Optional;";

        GovernanceContractScopeDbConnectionFactory sut = new(connectionString);

        using SqlConnection connection = (SqlConnection)sut.CreateConnection();

        connection.ConnectionString.Should().Contain("Encrypt=True");
    }
}
using ArchLucid.Contracts.ArchitectureIntelligence;
using ArchLucid.Persistence.ArchitectureIntelligence;
using ArchLucid.Persistence.Connections;

using Dapper;

using FluentAssertions;

using Microsoft.Data.SqlClient;

namespace ArchLucid.Persistence.Tests.Sql;

[Collection(nameof(SqlServerPersistenceCollection))]
[Trait("Category", "SqlServerContainer")]
public sealed class ArchitectureKnowledgeModelTransactionSqlTests(SqlServerPersistenceFixture fixture)
{
    [SkippableFact]
    public async Task Model_is_visible_in_caller_transaction_and_is_removed_on_rollback()
    {
        Skip.IfNot(fixture.IsSqlServerAvailable, SqlServerPersistenceFixture.SqlServerUnavailableSkipReason);

        SqlConnectionFactory connections = new(fixture.ConnectionString);
        DapperArchitectureIntelligencePersistence repository = new(connections);
        ArchitectureKnowledgeModel model = new()
        {
            ModelId = Guid.NewGuid().ToString("D"),
            TenantId = Guid.NewGuid().ToString("D"),
            RunId = Guid.NewGuid().ToString("D"),
        };

        await using SqlConnection connection = await connections.CreateOpenConnectionAsync(CancellationToken.None);
        await using SqlTransaction transaction = (SqlTransaction)await connection.BeginTransactionAsync();
        await repository.SaveModelInTransactionAsync(model, connection, transaction, CancellationToken.None);

        int rows = await connection.QuerySingleAsync<int>(
            "SELECT COUNT(*) FROM dbo.ArchitectureKnowledgeModels WHERE ModelId = @ModelId;",
            new { model.ModelId }, transaction);
        rows.Should().Be(1);

        await transaction.RollbackAsync();
        (await repository.GetModelAsync(model.TenantId, model.ModelId)).Should().BeNull();
    }
}

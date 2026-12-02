using System.Data;
using System.Data.Common;
using System.Globalization;
using System.Text.Json;

using ArchLucid.Contracts.Agents;
using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Requests;
using ArchLucid.Persistence.Connections;
using ArchLucid.Persistence.Data.Infrastructure;
using ArchLucid.Persistence.Data.Repositories;
using ArchLucid.Persistence.Sql;

using Microsoft.Data.SqlClient;

using Moq;
using Moq.Protected;

namespace ArchLucid.Persistence.Tests.Data.Repositories;

[Trait("Category", "Unit")]
public sealed class SqlRepositoryCommandReliabilityTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task TraceReplacement_BindsEveryStatementToOneTransaction(bool insertFails)
    {
        Mock<DbTransaction> transaction = new();
        var executed = new List<(string Sql, DbTransaction? Transaction)>();
        using CancellationTokenSource cancellation = new();
        Mock<DbConnection> connection = CreateConnection(() =>
        {
            Mock<DbCommand> command = CreateCommand();
            DbTransaction? attached = null;
            command.Protected().SetupSet<DbTransaction>("DbTransaction", ItExpr.IsAny<DbTransaction>())
                .Callback((DbTransaction value) => attached = value);
            command.Setup(c => c.ExecuteNonQueryAsync(cancellation.Token)).Returns(() =>
            {
                executed.Add((command.Object.CommandText, attached));
                return insertFails && command.Object.CommandText == AgentExecutionTraceSql.Insert
                    ? Task.FromException<int>(new InvalidOperationException("Synthetic insert failure"))
                    : Task.FromResult(1);
            });
            return command.Object;
        });
        connection.Protected().Setup<DbTransaction>("BeginDbTransaction", IsolationLevel.ReadCommitted)
            .Returns(transaction.Object);
        AgentExecutionTraceRepository repository = new(Factory(connection), Mock.Of<IReadOnlyDbConnectionFactory>());
        AgentExecutionTrace trace = new()
        {
            TraceId = "trace-0",
            RunId = "6664c767ba724232aa6a91f2e87a4612",
            TaskId = "task-0",
            AgentType = AgentType.Topology,
            AttemptIndex = 0,
            CreatedUtc = DateTime.UnixEpoch
        };

        if (insertFails)
        {
            InvalidOperationException exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                repository.CreateAsync(trace, cancellation.Token));
            Assert.Equal("Synthetic insert failure", exception.Message);
        }
        else
        {
            await repository.CreateAsync(trace, cancellation.Token);
        }

        Assert.Equal(
            [AgentExecutionTraceSql.DeleteLaterAttempts, AgentExecutionTraceSql.DeleteSameAttempt, AgentExecutionTraceSql.Insert],
            executed.Select(static row => row.Sql));
        Assert.All(executed, row => Assert.Same(transaction.Object, row.Transaction));
        transaction.Verify(t => t.Commit(), insertFails ? Times.Never() : Times.Once());
        transaction.Protected().Verify("Dispose", Times.Once(), new object[] { true });
    }

    [Theory]
    [InlineData(1)]
    [InlineData(1001)]
    public async Task RequestLookup_UsesBoundedScalarParametersDespiteJsonListHandler(int count)
    {
        ListStringTypeHandler.Register();
        string[] ids = Enumerable.Range(0, count).Select(i => $"req-{i:D4}").ToArray();
        string[] requested = [.. ids, " ", $" {ids[0]} "];
        List<string[]> observed = [];
        using CancellationTokenSource cancellation = new();
        Mock<DbConnection> connection = CreateConnection(() =>
        {
            Mock<DbCommand> command = CreateCommand();
            command.Protected().Setup<Task<DbDataReader>>(
                    "ExecuteDbDataReaderAsync", ItExpr.IsAny<CommandBehavior>(), ItExpr.Is<CancellationToken>(t => t == cancellation.Token))
                .Returns(() =>
                {
                    Assert.Contains("WHERE RequestId IN (", command.Object.CommandText, StringComparison.Ordinal);
                    Assert.InRange(command.Object.Parameters.Count, 1, 1000);
                    string[] values = command.Object.Parameters.Cast<DbParameter>()
                        .Select(parameter =>
                        {
                            Assert.Contains("@" + parameter.ParameterName.TrimStart('@'), command.Object.CommandText,
                                StringComparison.Ordinal);
                            return Assert.IsType<string>(parameter.Value);
                        }).ToArray();
                    observed.Add(values);
                    using DataTable rows = new() { Locale = CultureInfo.InvariantCulture };
                    rows.Columns.Add("RequestId", typeof(string));
                    rows.Columns.Add("RequestJson", typeof(string));
                    foreach (string id in values)
                    {
                        rows.Rows.Add(id, JsonSerializer.Serialize(
                            new ArchitectureRequest { RequestId = id }, ContractJson.Default));
                    }

                    return Task.FromResult<DbDataReader>(rows.CreateDataReader());
                });
            return command.Object;
        });
        ArchitectureRequestRepository repository = new(Factory(connection));

        IReadOnlyDictionary<string, ArchitectureRequest> result =
            await repository.ListByIdsAsync(requested, cancellation.Token);

        Assert.Equal(count == 1 ? 1 : 2, observed.Count);
        Assert.Equal(ids, observed.SelectMany(static chunk => chunk));
        Assert.Equal(ids.Order(StringComparer.Ordinal), result.Keys.Order(StringComparer.Ordinal));
        Assert.All(result, pair => Assert.Equal(pair.Key, pair.Value.RequestId));
    }

    private static IDbConnectionFactory Factory(Mock<DbConnection> connection)
    {
        Mock<IDbConnectionFactory> factory = new();
        factory.Setup(f => f.CreateOpenConnectionAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(connection.Object);
        return factory.Object;
    }

    private static Mock<DbConnection> CreateConnection(Func<DbCommand> createCommand)
    {
        Mock<DbConnection> connection = new();
        connection.SetupGet(c => c.State).Returns(ConnectionState.Open);
        connection.Protected().Setup<DbCommand>("CreateDbCommand").Returns(createCommand);
        return connection;
    }

    private static Mock<DbCommand> CreateCommand()
    {
        SqlCommand parameterFactory = new();
        Mock<DbCommand> command = new();
        command.Protected().Setup("Dispose", new object[] { true }).Callback(parameterFactory.Dispose);
        command.SetupProperty(c => c.CommandText);
        command.Protected().SetupGet<DbParameterCollection>("DbParameterCollection").Returns(parameterFactory.Parameters);
        command.Protected().Setup<DbParameter>("CreateDbParameter").Returns(() => new SqlParameter());
        return command;
    }
}

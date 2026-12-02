using System.Data;
using System.Data.Common;
using System.Globalization;

using ArchLucid.Core.Budgeting;
using ArchLucid.Persistence.Data.Infrastructure;
using ArchLucid.Persistence.Data.Repositories;
using ArchLucid.Persistence.Findings;
using ArchLucid.Persistence.Sql;

using Microsoft.Data.SqlClient;

using Moq;
using Moq.Protected;

namespace ArchLucid.Persistence.Tests.Findings;

[Trait("Category", "Unit")]
public sealed class FindingsAndBudgetSqlRegressionTests
{
    [Fact]
    public async Task SchemaProbe_UsesActiveCatalogAndSeesSubsequentSchemaChanges()
    {
        using CancellationTokenSource cancellation = new();
        int?[] values = [0, 1, 1];
        int executions = 0;
        Mock<DbConnection> CreateCatalog()
        {
            return CreateConnection(() =>
            {
                Mock<DbCommand> command = CreateCommand();
                command.Setup(c => c.ExecuteScalarAsync(cancellation.Token)).Returns(() =>
                    Task.FromResult<object?>(values[executions++]));
                return command.Object;
            });
        }

        Mock<DbConnection> older = CreateCatalog();
        Mock<DbConnection> newer = CreateCatalog();

        Assert.False(await FindingRecordsSchemaCapabilities.HasInsightDensityColumnsAsync(
            older.Object, cancellation.Token));
        Assert.True(await FindingRecordsSchemaCapabilities.HasInsightDensityColumnsAsync(
            newer.Object, cancellation.Token));
        Assert.True(await FindingRecordsSchemaCapabilities.HasInsightDensityColumnsAsync(
            older.Object, cancellation.Token));
        Assert.Equal(3, executions);
    }

    [Fact]
    public async Task SchemaProbe_ChecksEveryColumnSelectedByTheRelationalReader()
    {
        using CancellationTokenSource cancellation = new();
        Mock<DbConnection> connection = CreateConnection(() =>
        {
            Mock<DbCommand> command = CreateCommand();
            command.Setup(c => c.ExecuteScalarAsync(cancellation.Token)).Returns(() =>
            {
                string sql = command.Object.CommandText;
                foreach (string column in new[]
                         {
                             "InsightDensityScore", "Treatment", "Classification", "WhyThisIsNotGeneric",
                             "PrincipalArchitectValue", "DecisionConsequence"
                         })
                {
                    Assert.Contains($"COL_LENGTH(N'dbo.FindingRecords', N'{column}') IS NOT NULL",
                        sql, StringComparison.Ordinal);
                }

                return Task.FromResult<object?>(0);
            });
            return command.Object;
        });

        Assert.False(await FindingRecordsSchemaCapabilities.HasInsightDensityColumnsAsync(
            connection.Object, cancellation.Token));
        connection.Protected().Verify("CreateDbCommand", Times.Once());
    }

    [Fact]
    public async Task ChildSlices_BoundGuidParametersAndKeepPerFindingOrder()
    {
        List<Guid> ids = Enumerable.Range(0, 2101).Select(_ => Guid.NewGuid()).ToList();
        Guid first = ids[0];
        Guid last = ids[^1];
        List<Guid> observed = [];
        int reads = 0;
        int disposed = 0;
        using CancellationTokenSource cancellation = new();
        Mock<DbConnection> connection = CreateConnection(() =>
        {
            Assert.Equal(reads, disposed);
            Mock<DbCommand> command = CreateCommand(() => disposed++);
            SetReader(command, cancellation.Token, () =>
            {
                reads++;
                Assert.InRange(command.Object.Parameters.Count, 1, 500);
                Guid[] boundIds = command.Object.Parameters.Cast<DbParameter>()
                    .Select(p => Assert.IsType<Guid>(p.Value)).ToArray();
                observed.AddRange(boundIds);

                using DataTable rows = new() { Locale = CultureInfo.InvariantCulture };
                rows.Columns.Add("SliceKind", typeof(string));
                rows.Columns.Add("FindingRecordId", typeof(Guid));
                rows.Columns.Add("SortOrder", typeof(int));
                rows.Columns.Add("Item", typeof(string));
                rows.Columns.Add("PropertyKey", typeof(string));
                rows.Columns.Add("PropertyValue", typeof(string));
                if (boundIds.Contains(first))
                {
                    rows.Rows.Add("RelatedNodes", first, 0, "node-a", DBNull.Value, DBNull.Value);
                    rows.Rows.Add("RelatedNodes", first, 1, "node-b", DBNull.Value, DBNull.Value);
                }
                if (boundIds.Contains(last))
                    rows.Rows.Add("Properties", last, 0, DBNull.Value, "source", "fixture");

                return rows.CreateDataReader();
            });
            return command.Object;
        });

        List<Guid> input = [.. ids, first];
        var slices = await FindingsSnapshotChildRelationalSlices.LoadChildRelationalSlicesAsync(
            connection.Object, input, cancellation.Token);

        Assert.Equal(5, reads);
        Assert.Equal(reads, disposed);
        Assert.Equal(ids, observed);
        Assert.Equal(["node-a", "node-b"], slices.RelatedNodes[first]);
        Assert.Equal("fixture", slices.Properties[last]["source"]);
    }

    [Theory]
    [InlineData(LlmBudgetPeriod.Daily, false)]
    [InlineData(LlmBudgetPeriod.Daily, true)]
    [InlineData(LlmBudgetPeriod.JudgeDaily, false)]
    [InlineData(LlmBudgetPeriod.JudgeDaily, true)]
    [InlineData(LlmBudgetPeriod.Monthly, false)]
    [InlineData(LlmBudgetPeriod.Monthly, true)]
    public async Task NoOpSettlement_RequiresTheExpectedRowVersion(LlmBudgetPeriod period, bool current)
    {
        using CancellationTokenSource cancellation = new();
        byte[] storedVersion = [1, 2, 3];
        int probes = 0;
        Mock<DbConnection> connection = CreateConnection(() =>
        {
            Mock<DbCommand> command = CreateCommand();
            command.Setup(c => c.ExecuteNonQueryAsync(It.IsAny<CancellationToken>()))
                .Throws(new InvalidOperationException("No-op settlement must not write."));
            SetReader(command, cancellation.Token, () =>
            {
                probes++;
                using DataTable rows = new() { Locale = CultureInfo.InvariantCulture };
                if (command.Object.CommandText == LlmTenantBudgetSql.SelectSqlUtcYearMonth)
                {
                    rows.Columns.Add("UtcYear", typeof(int));
                    rows.Columns.Add("UtcMonth", typeof(int));
                    rows.Rows.Add(2026, 12);
                }
                else
                {
                    Assert.Equal(period switch
                    {
                        LlmBudgetPeriod.Daily => LlmTenantBudgetSql.SelectDaily,
                        LlmBudgetPeriod.JudgeDaily => LlmTenantBudgetSql.SelectJudgeDaily,
                        _ => LlmTenantBudgetSql.SelectMonthly
                    }, command.Object.CommandText);
                    rows.Columns.Add("RowVersion", typeof(byte[]));
                    rows.Rows.Add(storedVersion);
                }

                return rows.CreateDataReader();
            });
            return command.Object;
        });
        Mock<IDbConnectionFactory> factory = new();
        factory.Setup(f => f.CreateOpenConnectionAsync(cancellation.Token)).ReturnsAsync(connection.Object);

        LlmTenantBudgetSettleResult result = await new SqlLlmTenantBudgetRepository(factory.Object)
            .SettleAsync(new LlmTenantBudgetSettleRequest
            {
                TenantId = Guid.NewGuid(),
                Period = period,
                PeriodKey = period == LlmBudgetPeriod.Monthly ? "2026-11" : "2026-12-02",
                ExpectedRowVersion = current ? [.. storedVersion] : [1, 2, 4]
            }, cancellation.Token);

        Assert.Equal(period == LlmBudgetPeriod.Monthly ? 2 : 1, probes);
        Assert.Equal(!current, result.ConcurrencyConflict);
        Assert.False(result.ShouldEmitWarnAudit);
        if (!current)
        {
            Assert.Null(result.NewState);
            return;
        }

        Assert.Equal(storedVersion, result.NewState!.RowVersion);
        Assert.Equal(period == LlmBudgetPeriod.Monthly, result.PeriodKeyMismatch);
        Assert.Equal(period == LlmBudgetPeriod.Monthly ? "2026-12" : null, result.AuthoritativePeriodKey);
    }

    private static void SetReader(Mock<DbCommand> command, CancellationToken token, Func<DbDataReader> read) =>
        command.Protected().Setup<Task<DbDataReader>>(
                "ExecuteDbDataReaderAsync",
                ItExpr.IsAny<CommandBehavior>(),
                ItExpr.Is<CancellationToken>(actual => actual == token))
            .Returns(() => Task.FromResult(read()));

    private static Mock<DbConnection> CreateConnection(Func<DbCommand> createCommand)
    {
        Mock<DbConnection> connection = new();
        connection.SetupGet(c => c.State).Returns(ConnectionState.Open);
        connection.Protected().Setup<DbCommand>("CreateDbCommand").Returns(createCommand);
        return connection;
    }

    private static Mock<DbCommand> CreateCommand(Action? onDispose = null)
    {
        SqlCommand parameterFactory = new();
        Mock<DbCommand> command = new();
        command.SetupProperty(c => c.CommandText);
        command.Protected().Setup("Dispose", new object[] { true }).Callback(() =>
        {
            parameterFactory.Dispose();
            onDispose?.Invoke();
        });
        command.Protected().SetupGet<DbParameterCollection>("DbParameterCollection").Returns(parameterFactory.Parameters);
        command.Protected().Setup<DbParameter>("CreateDbParameter").Returns(() => new SqlParameter());
        return command;
    }
}

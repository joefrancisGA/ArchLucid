using System.Data;
using System.Data.Common;
using System.Globalization;

using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Data.Infrastructure;
using ArchLucid.Persistence.Models;
using ArchLucid.Persistence.Queries;
using ArchLucid.Persistence.Repositories;

using Microsoft.Data.SqlClient;

using Moq;
using Moq.Protected;

namespace ArchLucid.Persistence.Tests.Repositories;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class RunReadReliabilityRegressionTests
{
    [Fact]
    public async Task Roi_uses_a_wide_count_and_averages_fractional_milliseconds_before_rounding()
    {
        ScopeContext scope = NewScope();
        using CancellationTokenSource cancellation = new();
        Mock<DbConnection> connection = CreateConnection((command, ct) =>
        {
            Assert.Equal(cancellation.Token, ct);
            Assert.Contains("COUNT_BIG(*) AS TotalRuns", command.CommandText, StringComparison.Ordinal);
            Assert.Contains("AVG(CONVERT(decimal(24, 0), t.RequestDurationMs) + t.AgentExecutionDurationMs + t.ManualReviewDurationMs)",
                command.CommandText, StringComparison.Ordinal);
            Assert.Equal(scope.TenantId, command.Parameters["TenantId"].Value);
            Assert.Equal(scope.WorkspaceId, command.Parameters["WorkspaceId"].Value);
            Assert.Equal(scope.ProjectId, command.Parameters["ProjectId"].Value);
            return RowSet(
                [("TotalRuns", typeof(long)), ("TotalHoursSaved", typeof(decimal)), ("AverageTimeToCommitMs", typeof(decimal))],
                [2L, 1.25m, 10.5m]);
        });
        Mock<IDbConnectionFactory> factory = new();
        factory.Setup(f => f.CreateOpenConnectionAsync(cancellation.Token)).ReturnsAsync(connection.Object);

        RunRoiTelemetryAggregate result =
            await RunRoiTelemetryAggregateQuery.ReadAsync(factory.Object, scope, cancellation.Token);

        Assert.Equal(new RunRoiTelemetryAggregate(2, 1.25m, 11), result);
    }

    [Fact]
    public async Task Roi_normalizes_sql_null_aggregates_for_empty_scope()
    {
        Mock<DbConnection> connection = CreateConnection((_, _) => RowSet(
            [("TotalRuns", typeof(long)), ("TotalHoursSaved", typeof(decimal)), ("AverageTimeToCommitMs", typeof(decimal))],
            [0L, DBNull.Value, DBNull.Value]));
        Mock<IDbConnectionFactory> factory = new();
        factory.Setup(f => f.CreateOpenConnectionAsync(CancellationToken.None)).ReturnsAsync(connection.Object);

        Assert.Equal(RunRoiTelemetryAggregate.Empty,
            await RunRoiTelemetryAggregateQuery.ReadAsync(factory.Object, NewScope(), CancellationToken.None));
    }

    [Fact]
    public async Task Architecture_review_list_breaks_created_time_ties_in_sql_guid_order()
    {
        InMemoryRunRepository repository = new();
        ScopeContext scope = NewScope();
        Guid architecture = Guid.NewGuid();
        DateTime created = DateTime.UnixEpoch;
        Guid sqlFirst = Guid.Parse("10000000-0000-0000-0000-000000000002");
        Guid sqlSecond = Guid.Parse("f0000000-0000-0000-0000-000000000001");
        Guid older = Guid.NewGuid();

        await repository.SaveAsync(MakeRun(sqlSecond, created), CancellationToken.None);
        await repository.SaveAsync(MakeRun(older, created.AddSeconds(-1)), CancellationToken.None);
        await repository.SaveAsync(MakeRun(sqlFirst, created), CancellationToken.None);

        IReadOnlyList<RunRecord> result = await repository.ListByArchitectureIdAsync(scope, architecture, CancellationToken.None);
        Assert.Equal(new[] { sqlFirst, sqlSecond, older }, result.Select(row => row.RunId));

        RunRecord MakeRun(Guid id, DateTime time) => new()
        {
            RunId = id,
            TenantId = scope.TenantId,
            WorkspaceId = scope.WorkspaceId,
            ScopeProjectId = scope.ProjectId,
            ProjectId = "review-order-test",
            Description = "Synthetic review",
            ArchitectureId = architecture,
            CreatedUtc = time,
            IsSample = true
        };
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Coverage_releases_the_slot_before_legacy_read_and_skips_fallback_without_header(bool headerExists)
    {
        ScopeContext scope = NewScope();
        Guid snapshotId = Guid.NewGuid();
        using CancellationTokenSource cancellation = new();
        bool slotLeased = false;
        int readCount = 0;
        int fallbackCount = 0;
        FindingsSnapshot legacy = new() { FindingsSnapshotId = snapshotId };

        Mock<DbConnection> connection = CreateConnection((command, ct) =>
        {
            Assert.True(slotLeased);
            Assert.Equal(cancellation.Token, ct);
            Assert.Equal(snapshotId, command.Parameters["FindingsSnapshotId"].Value);
            Assert.Equal(scope.TenantId, command.Parameters["ScopeTenantId"].Value);
            Assert.Equal(scope.WorkspaceId, command.Parameters["ScopeWorkspaceId"].Value);
            Assert.Equal(scope.ProjectId, command.Parameters["ScopeProjectId"].Value);
            if (++readCount == 1)
                return RowSet([("FindingsSnapshotId", typeof(Guid))], headerExists ? [snapshotId] : null);

            Assert.Equal(2, readCount);
            return RowSet([("FindingId", typeof(string))], null);
        });
        connection.Setup(c => c.DisposeAsync()).Callback(() => slotLeased = false)
            .Returns(ValueTask.CompletedTask);

        FindingsSnapshot? result = await SqlFindingsSnapshotRepository.ReadCoverageProjectionAsync(
            scope,
            snapshotId,
            token =>
            {
                Assert.Equal(cancellation.Token, token);
                Assert.False(slotLeased);
                slotLeased = true;
                return Task.FromResult(connection.Object);
            },
            (legacyScope, id, ct) =>
            {
                Assert.False(slotLeased);
                Assert.Same(scope, legacyScope);
                Assert.Equal(snapshotId, id);
                Assert.Equal(cancellation.Token, ct);
                fallbackCount++;
                return Task.FromResult<FindingsSnapshot?>(legacy);
            },
            cancellation.Token);

        Assert.False(slotLeased);
        Assert.Equal(headerExists ? 2 : 1, readCount);
        Assert.Equal(headerExists ? 1 : 0, fallbackCount);
        Assert.Same(headerExists ? legacy : null, result);
    }

    private static ScopeContext NewScope() => new()
    {
        TenantId = Guid.NewGuid(),
        WorkspaceId = Guid.NewGuid(),
        ProjectId = Guid.NewGuid(),
    };

    private static Mock<DbConnection> CreateConnection(Func<DbCommand, CancellationToken, DbDataReader> buildReader)
    {
        Mock<DbConnection> connection = new();
        connection.SetupGet(c => c.State).Returns(ConnectionState.Open);
        connection.Protected().Setup<DbCommand>("CreateDbCommand").Returns(() =>
        {
            SqlCommand parameterFactory = new();
            Mock<DbCommand> command = new();
            command.SetupProperty(c => c.CommandText);
            command.Protected().Setup("Dispose", new object[] { true }).Callback(parameterFactory.Dispose);
            command.Protected().SetupGet<DbParameterCollection>("DbParameterCollection").Returns(parameterFactory.Parameters);
            command.Protected().Setup<DbParameter>("CreateDbParameter").Returns(() => new SqlParameter());
            command.Protected().Setup<Task<DbDataReader>>(
                    "ExecuteDbDataReaderAsync", ItExpr.IsAny<CommandBehavior>(), ItExpr.IsAny<CancellationToken>())
                .Returns((CommandBehavior _, CancellationToken ct) => Task.FromResult(buildReader(command.Object, ct)));
            return command.Object;
        });
        return connection;
    }

    private static DbDataReader RowSet((string Name, Type Type)[] columns, object[]? values)
    {
        using DataTable rows = new() { Locale = CultureInfo.InvariantCulture };
        foreach ((string name, Type type) in columns)
            rows.Columns.Add(name, type);

        if (values is not null)
            rows.Rows.Add(values);

        return rows.CreateDataReader();
    }
}

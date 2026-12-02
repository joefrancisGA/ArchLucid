using System.Data;
using System.Data.Common;
using System.Globalization;

using ArchLucid.Contracts.Drafts;
using ArchLucid.Persistence.Data.Infrastructure;
using ArchLucid.Persistence.Data.Repositories;
using ArchLucid.Persistence.Drafts;

using Dapper;

using Microsoft.Data.SqlClient;

using Moq;
using Moq.Protected;

namespace ArchLucid.Persistence.Tests.Repositories;

[Trait("Category", "Unit")]
public sealed class DraftAndHostLeaseSqlCommandTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void DraftSnapshot_OnlyAcceptsTheAuthoritativeRevision(bool current)
    {
        DateTime currentRevision = DateTime.UnixEpoch.AddTicks(3);
        DateTime revisionInSnapshot = current ? currentRevision : currentRevision.AddTicks(-1);
        string json = DraftRequestSnapshotSerializer.Serialize(new DraftRequestResponse { UpdatedUtc = revisionInSnapshot });

        bool accepted = DapperDraftRequestRepository.TryDeserializeReadModel(
            json, DraftRequestReadModelSchema.CurrentVersion, currentRevision, out DraftRequestResponse? snapshot);

        Assert.Equal(current, accepted);
        if (current)
            Assert.Equal(currentRevision, snapshot!.UpdatedUtc);
        else
            Assert.Null(snapshot);
    }

    [Theory]
    [InlineData("{")]
    [InlineData("null")]
    public void DraftSnapshot_UnusableJsonFallsBackToTheDocument(string json)
    {
        bool accepted = DapperDraftRequestRepository.TryDeserializeReadModel(
            json, DraftRequestReadModelSchema.CurrentVersion, DateTime.UnixEpoch, out DraftRequestResponse? snapshot);

        Assert.False(accepted);
        Assert.Null(snapshot);
    }

    [Fact]
    public async Task DraftHealCommand_UsesScopeAndExactDateTime2Revision()
    {
        Guid tenant = Guid.NewGuid();
        Guid workspace = Guid.NewGuid();
        Guid project = Guid.NewGuid();
        Guid draft = Guid.NewGuid();
        DateTime revision = DateTime.UnixEpoch.AddTicks(3);
        using CancellationTokenSource cancellation = new();
        bool executed = false;
        Mock<DbConnection> connection = CreateConnection(() =>
        {
            Mock<DbCommand> command = CreateCommand();
            command.Setup(x => x.ExecuteNonQueryAsync(cancellation.Token)).Returns(() =>
            {
                executed = true;
                string sql = command.Object.CommandText;
                Assert.Contains("AND TenantId = @TenantId", sql, StringComparison.Ordinal);
                Assert.Contains("AND WorkspaceId = @WorkspaceId", sql, StringComparison.Ordinal);
                Assert.Contains("AND ProjectId = @ProjectId", sql, StringComparison.Ordinal);
                Assert.Contains("AND UpdatedUtc = @ExpectedUpdatedUtc", sql, StringComparison.Ordinal);
                Assert.Equal(draft, command.Object.Parameters["DraftId"].Value);
                Assert.Equal(tenant, command.Object.Parameters["TenantId"].Value);
                Assert.Equal(workspace, command.Object.Parameters["WorkspaceId"].Value);
                Assert.Equal(project, command.Object.Parameters["ProjectId"].Value);
                DbParameter revisionParameter = command.Object.Parameters["ExpectedUpdatedUtc"];
                Assert.Equal(DbType.DateTime2, revisionParameter.DbType);
                Assert.Equal(revision, revisionParameter.Value);
                return Task.FromResult(0); // A competing advance leaves nothing to heal.
            });
            return command.Object;
        });

        await connection.Object.ExecuteAsync(DapperDraftRequestRepository.BuildReadModelHealCommand(
            draft, tenant, workspace, project, new DraftRequestResponse { UpdatedUtc = revision }, cancellation.Token));

        Assert.True(executed);
    }

    [Theory]
    [InlineData(null, false, true)]
    [InlineData("worker-local", false, true)]
    [InlineData("worker-other", true, true)]
    [InlineData("worker-other", false, false)]
    public async Task HostLease_DecisionAndExpiryUseDatabaseTime(
        string? holder, bool expiredAtDatabase, bool shouldAcquire)
    {
        int writes = 0;
        using CancellationTokenSource cancellation = new();
        Mock<DbTransaction> transaction = new();
        Mock<DbConnection> connection = CreateConnection(() =>
        {
            Mock<DbCommand> command = CreateCommand();
            command.Protected().Setup<Task<DbDataReader>>(
                    "ExecuteDbDataReaderAsync",
                    ItExpr.IsAny<CommandBehavior>(),
                    ItExpr.Is<CancellationToken>(token => token == cancellation.Token))
                .Returns(() =>
                {
                    string sql = command.Object.CommandText;
                    Assert.Contains("WITH (UPDLOCK, ROWLOCK)", sql, StringComparison.Ordinal);
                    Assert.Contains("LeaseExpiresUtc < SYSUTCDATETIME()", sql, StringComparison.Ordinal);
                    using DataTable rows = new() { Locale = CultureInfo.InvariantCulture };
                    rows.Columns.Add("HolderInstanceId", typeof(string));
                    rows.Columns.Add("IsExpired", typeof(bool));
                    if (holder is not null)
                        rows.Rows.Add(holder, expiredAtDatabase);

                    return Task.FromResult<DbDataReader>(rows.CreateDataReader());
                });
            command.Setup(x => x.ExecuteNonQueryAsync(cancellation.Token)).Returns(() =>
            {
                writes++;
                string operation = holder is null ? "INSERT INTO" : "UPDATE";
                Assert.Contains(operation, command.Object.CommandText, StringComparison.Ordinal);
                Assert.Contains("DATEADD(SECOND, @LeaseDurationSeconds, SYSUTCDATETIME())",
                    command.Object.CommandText, StringComparison.Ordinal);
                Assert.Equal(83, command.Object.Parameters["LeaseDurationSeconds"].Value);
                return Task.FromResult(1);
            });
            return command.Object;
        });
        connection.Protected().Setup<DbTransaction>("BeginDbTransaction", IsolationLevel.ReadCommitted)
            .Returns(transaction.Object);
        Mock<IDbConnectionFactory> factory = new();
        factory.Setup(f => f.CreateOpenConnectionAsync(cancellation.Token)).ReturnsAsync(connection.Object);

        bool acquired = await new SqlHostLeaderLeaseRepository(factory.Object)
            .TryAcquireOrRenewAsync("job-lease", "worker-local", 83, cancellation.Token);

        Assert.Equal(shouldAcquire, acquired);
        Assert.Equal(shouldAcquire ? 1 : 0, writes);
        transaction.Verify(t => t.Commit(), shouldAcquire ? Times.Once() : Times.Never());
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
        command.SetupProperty(c => c.CommandText);
        command.Protected().Setup("Dispose", new object[] { true }).Callback(parameterFactory.Dispose);
        command.Protected().SetupGet<DbParameterCollection>("DbParameterCollection").Returns(parameterFactory.Parameters);
        command.Protected().Setup<DbParameter>("CreateDbParameter").Returns(() => new SqlParameter());
        return command;
    }
}

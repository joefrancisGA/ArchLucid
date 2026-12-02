using System.Data;
using System.Data.Common;

using ArchLucid.Contracts.Persistence.Data;
using ArchLucid.Persistence.Connections;
using ArchLucid.Persistence.Provenance;

using Microsoft.Data.SqlClient;

using Moq;
using Moq.Protected;

namespace ArchLucid.Persistence.Tests.Repositories;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class ProvenanceSnapshotWriteTransactionTests
{
    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public async Task Save_enlists_the_batch_and_only_commits_its_own_successful_transaction(
        bool hasCallerTransaction, bool writeFails)
    {
        DecisionProvenanceSnapshot snapshot = new()
        {
            Id = Guid.NewGuid(),
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid(),
            RunId = Guid.NewGuid(),
            GraphJson = "{}",
            CreatedUtc = DateTime.UnixEpoch,
        };
        using CancellationTokenSource cancellation = new();
        SqlProvenanceSnapshotRepository repository = new(Mock.Of<ISqlConnectionFactory>());
        InvalidOperationException failure = new("Insert failed.");
        List<string> events = [];

        Mock<DbTransaction> transaction = new();
        transaction.Setup(x => x.CommitAsync(cancellation.Token)).Callback(() => events.Add("commit"))
            .Returns(Task.CompletedTask);
        transaction.Setup(x => x.DisposeAsync()).Callback(() => events.Add("dispose"))
            .Returns(ValueTask.CompletedTask);

        using SqlCommand sqlParameters = new();
        Mock<DbCommand> command = new();
        command.SetupProperty(x => x.CommandText);
        DbTransaction? enlisted = null;
        command.Protected().SetupGet<DbTransaction?>("DbTransaction").Returns(() => enlisted);
        command.Protected().SetupSet<DbTransaction?>("DbTransaction", ItExpr.IsAny<DbTransaction?>())
            .Callback((DbTransaction? value) => enlisted = value);
        command.Protected().SetupGet<DbParameterCollection>("DbParameterCollection").Returns(sqlParameters.Parameters);
        command.Protected().Setup<DbParameter>("CreateDbParameter").Returns(() => new SqlParameter());
        command.Setup(x => x.ExecuteNonQueryAsync(cancellation.Token)).Returns(() =>
        {
            events.Add("write");
            Assert.Same(transaction.Object, command.Object.Transaction);
            Assert.Contains("DELETE FROM dbo.ProvenanceSnapshots", command.Object.CommandText, StringComparison.Ordinal);
            Assert.Contains("INSERT INTO dbo.ProvenanceSnapshots", command.Object.CommandText, StringComparison.Ordinal);
            Assert.Equal(snapshot.TenantId, command.Object.Parameters["TenantId"].Value);
            Assert.Equal(snapshot.WorkspaceId, command.Object.Parameters["WorkspaceId"].Value);
            Assert.Equal(snapshot.ProjectId, command.Object.Parameters["ProjectId"].Value);
            Assert.Equal(snapshot.RunId, command.Object.Parameters["RunId"].Value);
            return writeFails ? Task.FromException<int>(failure) : Task.FromResult(1);
        });

        Mock<DbConnection> connection = new();
        connection.SetupGet(x => x.State).Returns(ConnectionState.Open);
        connection.Protected().Setup<DbCommand>("CreateDbCommand").Returns(command.Object);
        connection.Protected().Setup<ValueTask<DbTransaction>>(
                "BeginDbTransactionAsync", IsolationLevel.Serializable, cancellation.Token)
            .Callback(() => events.Add("begin"))
            .Returns(new ValueTask<DbTransaction>(transaction.Object));

        DbTransaction? inputTransaction = hasCallerTransaction ? transaction.Object : null;
        if (writeFails)
        {
            InvalidOperationException actual = await Assert.ThrowsAsync<InvalidOperationException>(
                () => repository.SaveAsync(snapshot, cancellation.Token, connection.Object, inputTransaction));
            Assert.Same(failure, actual);
        }
        else
        {
            await repository.SaveAsync(snapshot, cancellation.Token, connection.Object, inputTransaction);
        }

        string[] expected = hasCallerTransaction
            ? ["write"]
            : writeFails ? ["begin", "write", "dispose"] : ["begin", "write", "commit", "dispose"];
        Assert.Equal(expected, events);
        connection.Verify(c => c.Close(), Times.Never);
    }
}

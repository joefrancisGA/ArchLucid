using System.Data;

using ArchLucid.Application.Runs.Orchestration.Execute;
using ArchLucid.Contracts.Agents;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;
using ArchLucid.Decisioning.Decisions;
using ArchLucid.Persistence.Models;

using Microsoft.Extensions.Logging.Abstractions;

using Xunit;

namespace ArchLucid.Application.Tests.Runs.Orchestration.Execute;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class ArchitectureRunExecutePersistenceStageTests
{
    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task PersistAsync_PreservesOriginalFailure_WhenRollbackAlsoFails(bool partial, bool failOnCommit)
    {
        InvalidOperationException original = new("original persistence failure");
        RecordingUnitOfWork uow = new(failOnCommit ? original : null, new IOException("rollback failure"));
        RowWriter rows = new(failOnCommit ? null : original);
        ArchitectureRunExecutePersistenceStage stage = CreateStage(uow, rows);

        InvalidOperationException actual = await Assert.ThrowsAsync<InvalidOperationException>(
            () => PersistAsync(stage, partial, CancellationToken.None));

        Assert.Same(original, actual);
        Assert.Equal(1, uow.Rollbacks);
        Assert.Equal(failOnCommit ? 1 : 0, uow.Commits);
        Assert.True(uow.Disposed);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task PersistAsync_CanceledWrite_StillAttemptsRollback(bool partial)
    {
        using CancellationTokenSource cancellation = new();
        OperationCanceledException original = new(cancellation.Token);
        RecordingUnitOfWork uow = new(null, null);
        RowWriter rows = new(original, cancellation.Cancel);
        ArchitectureRunExecutePersistenceStage stage = CreateStage(uow, rows);

        OperationCanceledException actual = await Assert.ThrowsAsync<OperationCanceledException>(
            () => PersistAsync(stage, partial, cancellation.Token));

        Assert.Same(original, actual);
        Assert.Equal(1, uow.Rollbacks);
        Assert.False(uow.RollbackToken.CanBeCanceled);
        Assert.Equal(0, uow.Commits);
        Assert.True(uow.Disposed);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task PersistAsync_Success_CommitsWithoutRollback(bool partial)
    {
        RecordingUnitOfWork uow = new(null, null);
        RowWriter rows = new(null);
        ArchitectureRunExecutePersistenceStage stage = CreateStage(uow, rows);

        await PersistAsync(stage, partial, CancellationToken.None);

        Assert.Equal(partial ? 0 : 1, rows.FullWrites);
        Assert.Equal(partial ? 1 : 0, rows.PartialWrites);
        Assert.Equal(1, uow.Commits);
        Assert.Equal(0, uow.Rollbacks);
        Assert.True(uow.Disposed);
    }

    private static ArchitectureRunExecutePersistenceStage CreateStage(RecordingUnitOfWork uow, RowWriter rows) =>
        new(new FixedFactory(uow), rows, NullLogger<ArchitectureRunExecutePersistenceStage>.Instance);

    private static Task PersistAsync(ArchitectureRunExecutePersistenceStage stage, bool partial, CancellationToken ct) =>
        partial
            ? stage.PersistPartialExecutePhaseAsync(new AgentEvidencePackage(), [], [], ct)
            : stage.PersistExecutePhaseAsync(new AgentEvidencePackage(), [], [], ct);

    private sealed class FixedFactory(RecordingUnitOfWork uow) : IArchLucidUnitOfWorkFactory
    {
        public Task<IArchLucidUnitOfWork> CreateAsync(CancellationToken ct) => Task.FromResult<IArchLucidUnitOfWork>(uow);
    }

    private sealed class RowWriter(Exception? error, Action? beforeWrite = null) : IArchitectureRunExecutePersistRowsStage
    {
        public int FullWrites { get; private set; }
        public int PartialWrites { get; private set; }

        public Task PersistExecutePhaseRowsAsync(AgentEvidencePackage evidence, IReadOnlyList<AgentResult> results,
            IReadOnlyList<AgentEvaluation> evaluations, IArchLucidUnitOfWork uow, CancellationToken cancellationToken)
        {
            FullWrites++;
            return WriteAsync();
        }

        public Task PersistPartialExecutePhaseRowsAsync(AgentEvidencePackage evidence, IReadOnlyList<AgentResult> results,
            IReadOnlyList<AgentEvaluation> evaluations, IArchLucidUnitOfWork uow, CancellationToken cancellationToken)
        {
            PartialWrites++;
            return WriteAsync();
        }

        private Task WriteAsync()
        {
            beforeWrite?.Invoke();
            return error is null ? Task.CompletedTask : Task.FromException(error);
        }

        public Task<RunRecord?> TryLoadRunHeaderForStampingAsync(string runId, ScopeContext scope, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public void StampTaskExecutionModesOnResults(IReadOnlyList<AgentResult> results, RunRecord? header) =>
            throw new NotSupportedException();
    }

    private sealed class RecordingUnitOfWork(Exception? commitError, Exception? rollbackError) : IArchLucidUnitOfWork
    {
        public bool SupportsExternalTransaction => true;
        public IDbConnection Connection => throw new NotSupportedException();
        public IDbTransaction Transaction => throw new NotSupportedException();
        public int Commits { get; private set; }
        public int Rollbacks { get; private set; }
        public CancellationToken RollbackToken { get; private set; }
        public bool Disposed { get; private set; }

        public Task CommitAsync(CancellationToken ct)
        {
            Commits++;
            return commitError is null ? Task.CompletedTask : Task.FromException(commitError);
        }

        public Task RollbackAsync(CancellationToken ct)
        {
            Rollbacks++;
            RollbackToken = ct;
            ct.ThrowIfCancellationRequested();
            return rollbackError is null ? Task.CompletedTask : Task.FromException(rollbackError);
        }

        public ValueTask DisposeAsync()
        {
            Disposed = true;
            return ValueTask.CompletedTask;
        }
    }
}

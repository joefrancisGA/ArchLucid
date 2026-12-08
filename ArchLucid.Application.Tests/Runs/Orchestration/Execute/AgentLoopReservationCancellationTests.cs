using ArchLucid.Application.Budgeting;
using ArchLucid.Application.Common;
using ArchLucid.Application.Decisions;
using ArchLucid.Application.Runs.Orchestration.Execute;
using ArchLucid.Contracts.Abstractions.Agents;
using ArchLucid.Contracts.Agents;
using ArchLucid.Core.Budgeting;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.Scoping;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using Moq;

namespace ArchLucid.Application.Tests.Runs.Orchestration.Execute;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class AgentLoopReservationCancellationTests
{
    [Fact]
    public async Task Cancellation_after_reservation_releases_once_without_agent_execution()
    {
        var store = new InMemoryRunScopedLlmBudgetReservationStore();
        Guid tenant = Guid.NewGuid();
        string cancelledRun = Guid.NewGuid().ToString();
        string nextRun = Guid.NewGuid().ToString();
        var first = Request(cancelledRun, 8m);
        var contending = Request(nextRun, 8m);
        using var cancellation = new CancellationTokenSource();
        CancellationToken ct = cancellation.Token;

        var scope = new Mock<IScopeContextProvider>(MockBehavior.Strict);
        scope.Setup(provider => provider.GetCurrentScope()).Returns(new ScopeContext { TenantId = tenant });
        var budget = new Mock<IRunScopedLlmBudgetReservationService>(MockBehavior.Strict);
        budget.Setup(service => service.AdmitBeforeAgentBatchAsync(tenant, cancelledRun, 1, ct))
            .Returns(async () =>
            {
                Assert.True((await store.TryReserveAsync(first, ct)).Allowed);
                return RunScopedLlmBudgetAdmitResult.Permit(first.ReservationId, first.ReserveUsd);
            });
        budget.Setup(service => service.ReleaseAsync(first.ReservationId, CancellationToken.None))
            .Returns(() => store.ReleaseAsync(first.ReservationId, CancellationToken.None));
        var gate = new Mock<IArchitectureRunExecutePreExecuteStage>(MockBehavior.Strict);
        gate.Setup(stage => stage.ThrowIfCooperativeCancelRequestedAsync(cancelledRun, ct)).Returns(async () =>
        {
            Assert.False((await store.TryReserveAsync(contending)).Allowed);
            cancellation.Cancel();
            ct.ThrowIfCancellationRequested();
        });
        var executor = new Mock<IAgentExecutor>(MockBehavior.Strict);
        var sut = new AgentLoopInvokeStage(scope.Object, executor.Object, Mock.Of<IAgentEvaluationService>(),
            gate.Object, Mock.Of<IArchitectureRunExecutePersistenceStage>(), Mock.Of<IArchitectureRunExecuteFailureRecorder>(),
            budget.Object, Options.Create(new AgentOutputQualityGateOptions()), Mock.Of<IBaselineMutationAuditService>(),
            NullLogger<AgentLoopInvokeStage>.Instance);
        var prepared = new AgentLoopPreparedBatch
        {
            Run = new(),
            RunId = cancelledRun,
            Actor = "fixture",
            Request = new(),
            Evidence = new() { RunId = cancelledRun },
            Tasks = [new AgentTask { RunId = cancelledRun, TaskId = "investigate" }],
            ScheduledTaskIds = "investigate",
            BeginGovernanceScope = () => Mock.Of<IDisposable>(),
        };

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => sut.InvokeAsync(prepared, ct));
        executor.VerifyNoOtherCalls();
        budget.Verify(service => service.AdmitBeforeAgentBatchAsync(tenant, cancelledRun, 1, ct), Times.Once);
        budget.Verify(service => service.ReleaseAsync(first.ReservationId, CancellationToken.None), Times.Once);
        budget.VerifyNoOtherCalls();
        Assert.True((await store.TryReserveAsync(contending)).Allowed);
        Assert.False((await store.TryReserveAsync(Request(Guid.NewGuid().ToString(), 1m))).Allowed);

        RunScopedLlmBudgetReservationRequest Request(string runId, decimal amount)
        {
            var now = DateTimeOffset.UnixEpoch;

            return new()
            {
                ReservationId = Guid.NewGuid(),
                TenantId = tenant,
                RunId = runId,
                IdempotencyKey = runId,
                PeriodKey = now.ToString("yyyy-MM"),
                UtcNow = now,
                CurrentPressureUsd = 2m,
                ReserveUsd = amount,
                HardCapUsd = 10m,
                AccountingGracePercent = 0m,
                ReservationTtl = TimeSpan.FromMinutes(10),
            };
        }
    }
}

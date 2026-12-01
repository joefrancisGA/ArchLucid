using ArchLucid.Application;
using ArchLucid.Application.Governance;
using ArchLucid.Application.Runs;
using ArchLucid.Application.Runs.Orchestration;
using ArchLucid.Contracts.Governance;
using ArchLucid.Contracts.Metadata;
using ArchLucid.Contracts.Requests;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Persistence.Ports;
using ArchLucid.Core.Scoping;
using ArchLucid.Decisioning.Advisory.Scheduling;
using ArchLucid.Persistence.Data.Repositories;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Models;

using FluentAssertions;

using Microsoft.Extensions.Logging.Abstractions;

using Moq;

namespace ArchLucid.Application.Tests.Governance;

[Trait("Category", "Unit")]
public sealed class RecurringArchitectureReviewTriggerServiceTests
{
    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public async Task TriggerScheduleAsync_persists_checkpoint_and_records_execution_outcome(
        bool notificationFails, bool completionWriteFails)
    {
        Guid scheduleId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        Guid tenantId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        Guid sourceRunId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
        Guid newRunId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");
        DateTime nextRun = new(2026, 6, 7, 8, 0, 0, DateTimeKind.Utc);

        ArchitectureReviewRecurrenceSchedule schedule = new()
        {
            ScheduleId = scheduleId,
            TenantId = tenantId,
            WorkspaceId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd"),
            ProjectId = Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee"),
            SourceRunId = sourceRunId,
            CronExpression = "0 8 * * 1",
            NextRunUtc = new DateTime(2026, 5, 31, 8, 0, 0, DateTimeKind.Utc),
        };

        InvalidOperationException completionWriteFailure = new("schedule persistence unavailable");
        List<string> callOrder = [];
        Mock<IArchitectureReviewRecurrenceScheduleRepository> schedules = new();
        schedules
            .Setup(repo => repo.UpdateAsync(It.IsAny<ArchitectureReviewRecurrenceSchedule>(), It.IsAny<CancellationToken>()))
            .Callback(() => callOrder.Add("update"))
            .Returns(() => completionWriteFails && schedule.LastRunStatus == RecurrenceRunStatuses.Succeeded
                ? Task.FromException(completionWriteFailure)
                : Task.CompletedTask);

        Mock<IRunRepository> runs = new();
        runs
            .Setup(repo => repo.GetByIdAsync(It.IsAny<ScopeContext>(), sourceRunId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                new RunRecord
                {
                    RunId = sourceRunId,
                    TenantId = schedule.TenantId,
                    WorkspaceId = schedule.WorkspaceId,
                    ScopeProjectId = schedule.ProjectId,
                    ArchitectureRequestId = "req-1",
                });

        Mock<IArchitectureRequestRepository> requests = new();
        requests
            .Setup(repo => repo.GetByIdAsync("req-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ArchitectureRequest { RequestId = "req-1" });

        Mock<IArchitectureRunCreateOrchestrator> create = new();
        create
            .Setup(o => o.CreateRunAsync(It.IsAny<ArchitectureRequest>(), null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                new CreateRunResult
                {
                    Run = new ArchitectureRun { RunId = newRunId.ToString("N") },
                })
            .Callback(() => callOrder.Add("create"));

        Mock<IArchitectureRunExecuteOrchestrator> execute = new();
        execute
            .Setup(o => o.ExecuteRunAsync(newRunId.ToString("N"), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ExecuteRunResult { RunId = newRunId.ToString("N") })
            .Callback(() => callOrder.Add("execute"));

        Mock<IScanScheduleCalculator> calculator = new();
        calculator
            .Setup(c => c.ComputeNextRunUtc(schedule.CronExpression, It.IsAny<DateTime>()))
            .Returns(nextRun);

        Mock<IRecurrenceCompletionNotificationService> notifications = new();
        notifications
            .Setup(n => n.NotifyCompletionAsync(schedule, newRunId, It.IsAny<CancellationToken>()))
            .Returns(() => notificationFails
                ? Task.FromException(new InvalidOperationException("notification unavailable"))
                : Task.CompletedTask);

        RecurringArchitectureReviewTriggerService sut = new(
            schedules.Object,
            runs.Object,
            requests.Object,
            create.Object,
            execute.Object,
            Mock.Of<IReRunExecuteSealedManifestPinGate>(),
            calculator.Object,
            notifications.Object,
            Mock.Of<IAuditService>(),
            NullLogger<RecurringArchitectureReviewTriggerService>.Instance);

        if (completionWriteFails)
        {
            Func<Task> trigger = () => sut.TriggerScheduleAsync(schedule, CancellationToken.None);
            var result = await trigger.Should().ThrowAsync<InvalidOperationException>();
            result.Which.Should().BeSameAs(completionWriteFailure);
        }
        else
        {
            await sut.TriggerScheduleAsync(schedule, CancellationToken.None);
        }

        notifications.Verify(
            n => n.NotifyCompletionAsync(schedule, newRunId, CancellationToken.None), completionWriteFails ? Times.Never() : Times.Once());
        callOrder.Should().Equal("create", "update", "execute", "update");
        schedule.IsEnabled.Should().BeTrue();
        schedule.LastErrorMessage.Should().BeNull();
        schedule.LastTriggeredRunId.Should().Be(newRunId);
        schedule.NextRunUtc.Should().Be(nextRun);
        schedule.LastRunStatus.Should().Be(RecurrenceRunStatuses.Succeeded);
        schedule.ConsecutiveFailureCount.Should().Be(0);
    }
}

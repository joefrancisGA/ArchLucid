using ArchLucid.Contracts.Advisory.Delivery;
using ArchLucid.Contracts.Advisory.Scheduling;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Advisory;

using FluentAssertions;

namespace ArchLucid.Persistence.Tests.Advisory;

[Trait("Category", "Unit")]
public sealed class InMemoryAdvisoryRepositoryCoverageTests
{
    [Fact]
    public async Task Advisory_scan_execution_repository_does_not_apply_canceled_writes()
    {
        InMemoryAdvisoryScanExecutionRepository sut = new();
        AdvisoryScanExecution execution = new() { Status = "Started" };
        CancellationToken canceled = new(canceled: true);
        ScopeContext scope = new();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => sut.CreateAsync(execution, canceled));
        Assert.Empty(await sut.ListByScheduleAsync(scope, execution.ScheduleId, 1, CancellationToken.None));

        await sut.CreateAsync(execution, CancellationToken.None);
        execution.Status = "Completed";
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => sut.UpdateAsync(execution, canceled));
        AdvisoryScanExecution saved = Assert.Single(
            await sut.ListByScheduleAsync(scope, execution.ScheduleId, 1, CancellationToken.None));
        Assert.Equal("Started", saved.Status);
    }

    [Fact]
    public async Task Advisory_scan_execution_repository_lists_by_schedule()
    {
        InMemoryAdvisoryScanExecutionRepository sut = new();
        Guid scheduleId = Guid.NewGuid();
        AdvisoryScanExecution older = new()
        {
            ScheduleId = scheduleId,
            StartedUtc = DateTime.UtcNow.AddHours(-2),
            Status = "Completed",
        };
        AdvisoryScanExecution newer = new()
        {
            ScheduleId = scheduleId,
            StartedUtc = DateTime.UtcNow.AddHours(-1),
            Status = "Completed",
        };

        await sut.CreateAsync(older, CancellationToken.None);
        await sut.CreateAsync(newer, CancellationToken.None);

        ScopeContext scope = new();
        IReadOnlyList<AdvisoryScanExecution> listed =
            await sut.ListByScheduleAsync(scope, scheduleId, take: 10, CancellationToken.None);

        listed.Should().HaveCount(2);
        listed[0].ExecutionId.Should().Be(newer.ExecutionId);
    }

    [Fact]
    public async Task Advisory_scan_execution_repository_honors_canceled_history_read()
    {
        InMemoryAdvisoryScanExecutionRepository sut = new();
        CancellationToken token = new(canceled: true);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            sut.ListByScheduleAsync(new ScopeContext(), Guid.NewGuid(), take: 1, token));
    }

    [Fact]
    public async Task Advisory_scan_execution_repository_lists_detached_summaries_and_publishes_changes_only_after_update()
    {
        InMemoryAdvisoryScanExecutionRepository sut = new();
        DateTime completedUtc = new(2026, 7, 10, 11, 0, 0, DateTimeKind.Utc);
        AdvisoryScanExecution execution = new()
        {
            Status = "Started",
            ResultJson = "{}",
        };

        await sut.CreateAsync(execution, CancellationToken.None);
        execution.Status = "Completed";
        execution.CompletedUtc = completedUtc;
        execution.ResultJson = """{"findings":1}""";

        ScopeContext scope = new();
        IReadOnlyList<AdvisoryScanExecution> before =
            await sut.ListByScheduleAsync(scope, execution.ScheduleId, take: 1, CancellationToken.None);
        AdvisoryScanExecution original = before.Should().ContainSingle().Subject;
        original.Status.Should().Be("Started");
        original.CompletedUtc.Should().BeNull();
        original.ResultJson.Should().BeEmpty();

        await sut.UpdateAsync(execution, CancellationToken.None);
        execution.Status = "Failed";

        IReadOnlyList<AdvisoryScanExecution> listed =
            await sut.ListByScheduleAsync(scope, execution.ScheduleId, take: 1, CancellationToken.None);

        listed.Should().ContainSingle();
        listed[0].Status.Should().Be("Completed");
        listed[0].CompletedUtc.Should().Be(completedUtc);
        listed[0].ResultJson.Should().BeEmpty();
        listed[0].Status = "Failed";

        IReadOnlyList<AdvisoryScanExecution> reloaded =
            await sut.ListByScheduleAsync(scope, execution.ScheduleId, take: 1, CancellationToken.None);
        reloaded.Should().ContainSingle().Subject.Status.Should().Be("Completed");
    }

    [Fact]
    public async Task Digest_delivery_attempt_repository_lists_by_digest_and_subscription()
    {
        InMemoryDigestDeliveryAttemptRepository sut = new();
        Guid digestId = Guid.NewGuid();
        Guid subscriptionId = Guid.NewGuid();

        DigestDeliveryAttempt first = new()
        {
            DigestId = digestId,
            SubscriptionId = subscriptionId,
            ChannelType = "email",
            Destination = "a@example.com",
            AttemptedUtc = DateTime.UtcNow.AddMinutes(-5),
            Status = DigestDeliveryStatus.Succeeded,
        };

        DigestDeliveryAttempt second = new()
        {
            DigestId = digestId,
            SubscriptionId = subscriptionId,
            ChannelType = "email",
            Destination = "a@example.com",
            AttemptedUtc = DateTime.UtcNow,
            Status = DigestDeliveryStatus.Failed,
            ErrorMessage = "smtp timeout",
        };

        await sut.CreateAsync(first, CancellationToken.None);
        await sut.CreateAsync(second, CancellationToken.None);

        IReadOnlyList<DigestDeliveryAttempt> byDigest =
            await sut.ListByDigestAsync(new ScopeContext(), digestId, CancellationToken.None);

        byDigest.Should().HaveCount(2);
        byDigest[0].AttemptId.Should().Be(second.AttemptId);

        IReadOnlyList<DigestDeliveryAttempt> byDigestIds =
            await sut.ListByDigestIdsAsync(
                [digestId, Guid.NewGuid()],
                tenantId: Guid.Empty,
                workspaceId: Guid.Empty,
                projectId: Guid.Empty,
                CancellationToken.None);

        byDigestIds.Should().HaveCount(2);
        byDigestIds.Select(a => a.AttemptId).Should().BeEquivalentTo(byDigest.Select(a => a.AttemptId));

        IReadOnlyList<DigestDeliveryAttempt> bySubscription =
            await sut.ListBySubscriptionAsync(new ScopeContext(), subscriptionId, take: 10, CancellationToken.None);

        bySubscription.Should().HaveCount(2);
    }

    [Fact]
    public async Task Digest_delivery_attempt_repository_does_not_apply_canceled_writes()
    {
        InMemoryDigestDeliveryAttemptRepository sut = new();
        DigestDeliveryAttempt attempt = new() { Status = DigestDeliveryStatus.Started };
        CancellationToken canceled = new(canceled: true);
        ScopeContext scope = new();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => sut.CreateAsync(attempt, canceled));
        (await sut.ListByDigestAsync(scope, attempt.DigestId, CancellationToken.None)).Should().BeEmpty();

        await sut.CreateAsync(attempt, CancellationToken.None);
        attempt.Status = DigestDeliveryStatus.Succeeded;
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => sut.UpdateAsync(attempt, canceled));
        IReadOnlyList<DigestDeliveryAttempt> history =
            await sut.ListByDigestAsync(scope, attempt.DigestId, CancellationToken.None);

        history.Should().ContainSingle().Which.Status.Should().Be(DigestDeliveryStatus.Started);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(201, 200)]
    public async Task Digest_delivery_attempt_repository_bounds_subscription_history(int take, int expectedCount)
    {
        InMemoryDigestDeliveryAttemptRepository sut = new();
        Guid subscriptionId = Guid.NewGuid();
        DateTime firstAttemptUtc = DateTime.UtcNow;
        DigestDeliveryAttempt latest = new()
        {
            SubscriptionId = subscriptionId,
            AttemptedUtc = firstAttemptUtc.AddMinutes(201),
        };

        for (int i = 0; i < 200; i++)
        {
            await sut.CreateAsync(new DigestDeliveryAttempt
            {
                SubscriptionId = subscriptionId,
                AttemptedUtc = firstAttemptUtc.AddMinutes(i),
            }, CancellationToken.None);
        }

        await sut.CreateAsync(latest, CancellationToken.None);
        IReadOnlyList<DigestDeliveryAttempt> history =
            await sut.ListBySubscriptionAsync(new ScopeContext(), subscriptionId, take, CancellationToken.None);

        history.Should().HaveCount(expectedCount);
        history[0].AttemptId.Should().Be(latest.AttemptId);
    }
}

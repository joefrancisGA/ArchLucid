using ArchLucid.Core;
using ArchLucid.Core.Authority;
using ArchLucid.Persistence.Orchestration;

namespace ArchLucid.Persistence.Tests.Orchestration;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class SqlTenantAuthorityPipelineConcurrencyGateTests
{
    [Fact]
    public async Task Waiting_rechecks_age_after_a_lease_passes_the_recognition_horizon()
    {
        DateTimeOffset start = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
        TestClock clock = new(start);
        TimeSpan horizon = TimeSpan.FromHours(2);
        DateTime acquired = start.UtcDateTime - horizon + TimeSpan.FromSeconds(1);
        List<DateTime> cutoffs = [];
        using CancellationTokenSource cancellation = new();

        await SqlTenantAuthorityPipelineConcurrencyGate.WaitForLeaseAsync(
            clock, horizon, TimeSpan.Zero, false,
            (cutoff, ct) =>
            {
                Assert.Equal(cancellation.Token, ct);
                cutoffs.Add(cutoff);
                if (cutoffs.Count == 1)
                    clock.Now += TimeSpan.FromSeconds(2);
                Assert.InRange(cutoffs.Count, 1, 2);
                return Task.FromResult(acquired < cutoff);
            },
            cancellation.Token);

        Assert.Equal(new[] { start.UtcDateTime - horizon, clock.Now.UtcDateTime - horizon }, cutoffs);
    }

    [Fact]
    public async Task Fail_fast_tries_once_and_never_waits()
    {
        int attempts = 0;
        await Assert.ThrowsAsync<AuthorityTenantConcurrencyLimitExceededException>(
            () => SqlTenantAuthorityPipelineConcurrencyGate.WaitForLeaseAsync(
                TimeProvider.System, TimeSpan.FromHours(2), TimeSpan.FromMilliseconds(10), true,
                (_, _) =>
                {
                    attempts++;
                    return Task.FromResult(false);
                },
                CancellationToken.None));

        Assert.Equal(1, attempts);
    }

    [Fact]
    public async Task Canceled_wait_does_not_issue_another_acquire()
    {
        using CancellationTokenSource cancellation = new();
        int attempts = 0;
        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => SqlTenantAuthorityPipelineConcurrencyGate.WaitForLeaseAsync(
                TimeProvider.System, TimeSpan.FromHours(2), TimeSpan.FromMilliseconds(10), false,
                (_, _) =>
                {
                    attempts++;
                    cancellation.Cancel();
                    return Task.FromResult(false);
                },
                cancellation.Token));

        Assert.Equal(1, attempts);
    }

    private sealed class TestClock(DateTimeOffset now) : TimeProvider
    {
        internal DateTimeOffset Now { get; set; } = now;

        public override DateTimeOffset GetUtcNow() => Now;
    }
}

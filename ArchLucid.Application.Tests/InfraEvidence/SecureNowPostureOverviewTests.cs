using ArchLucid.Application.InfraEvidence;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;

using Microsoft.Extensions.Time.Testing;

using Moq;

using static ArchLucid.Core.InfraEvidence.PostureLedger;

using Xunit;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class SecureNowPostureOverviewTests
{
    private static readonly DateTime UtcNow = new(2026, 12, 5, 16, 0, 0, DateTimeKind.Utc);
    private static readonly Guid Subscription = Guid.NewGuid();
    private static readonly string Projection = new('A', 64);
    private static readonly string NewProjection = new('B', 64);

    [Fact]
    public async Task Equivalent_exposure_count_is_zero_but_changed_assets_are_not_erased()
    {
        var baseline = Accept(Capture(60, Projection, true, Guid.NewGuid()));
        var latest = Capture(2, Projection, true, Guid.NewGuid());

        var result = await Create(baseline, [latest]).ReadAsync(Subscription, CancellationToken.None);

        Assert.Equal("known", result.Comparison);
        Assert.Equal(0, result.BaselineDelta);
        Assert.Equal(1, result.NewlyExposedCount);
        Assert.Equal(1, result.NewlyResolvedCount);
        Assert.Equal(baseline.DesignationId, result.AcceptedBaseline?.DesignationId);
        Assert.Equal(latest.CaptureId, Assert.Single(result.CompleteObservations).CaptureId);
    }

    [Theory]
    [InlineData("incomplete", "unknown", "latest-coverage-incomplete")]
    [InlineData("projection", "incomparable", "projection-changed")]
    [InlineData("foreign", "unknown", "observation-history-unbounded-or-foreign")]
    [InlineData("stale", "unknown", "recent-observation-missing")]
    [InlineData("tie", "unknown", "latest-observation-ambiguous")]
    [InlineData("no-baseline", "unknown", "accepted-baseline-unavailable")]
    public async Task Missing_or_incompatible_evidence_never_produces_a_delta_or_falls_back(
        string variation, string state, string reason)
    {
        var baseline = Accept(Capture(60, Projection, true));
        var previous = Capture(5, Projection, true, Guid.NewGuid());
        var latest = Capture(2, variation == "projection" ? NewProjection : Projection, variation != "incomplete");
        IReadOnlyList<Observation> history = variation switch
        {
            "foreign" => [latest with { SubscriptionId = Guid.NewGuid() }, previous],
            "stale" => [Capture(50, Projection, true)],
            "tie" => [latest, Capture(2, Projection, true)],
            _ => [latest, previous],
        };

        var result = await Create(variation == "no-baseline" ? null : baseline, history)
            .ReadAsync(Subscription, CancellationToken.None);

        Assert.Equal(state, result.Comparison);
        Assert.Equal(reason, result.Reason);
        Assert.Null(result.BaselineDelta);
        Assert.Null(result.NewlyExposedCount);

        if (variation == "foreign")
        {
            Assert.Null(result.AcceptedBaseline);
            Assert.Empty(result.CompleteObservations);
        }

        if (variation == "incomplete")
            Assert.Equal(previous.CaptureId, Assert.Single(result.CompleteObservations).CaptureId);
    }

    [Fact]
    public async Task Bounded_recent_sample_preserves_exact_positive_change_and_flags_truncation()
    {
        var baseline = Accept(Capture(80, Projection, true));
        var history = Enumerable.Range(1, 9).Select(day => Capture(day, Projection, true, Guid.NewGuid())).ToArray();

        var result = await Create(baseline, history).ReadAsync(Subscription, CancellationToken.None);

        Assert.True(result.RecentSampleLimited);
        Assert.Equal(8, result.CompleteObservations.Count);
        Assert.Equal(1, result.LatestIntendedExposureCount);
        Assert.Equal(1, result.BaselineDelta);
        Assert.Equal(1, result.NewlyExposedCount);
    }

    [Fact]
    public async Task Known_trend_surfaces_longitudinal_window_fields_and_canonical_reason()
    {
        var baseline = Accept(Capture(90, Projection, true));
        Guid[] chain = [Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()];
        Observation[] history =
        [
            Capture(2, Projection, true, chain[2]),
            Capture(31, Projection, true, chain[0], chain[1]),
            Capture(60, Projection, true, chain[0]),
            Capture(90, Projection, true),
        ];

        var result = await Create(baseline, history).ReadAsync(Subscription, CancellationToken.None);

        Assert.Equal("known", result.Comparison);
        Assert.Equal("comparable", result.Reason);
        Assert.NotNull(result.RollingWindowDelta);
        Assert.NotNull(result.ChangePerDay);
        Assert.True(result.SustainedAboveBaseline);
    }

    [Theory]
    [InlineData("before")]
    [InlineData("baseline")]
    [InlineData("ledger")]
    public async Task Cancellation_prevents_later_reads_and_a_late_view(string canceledDuring)
    {
        using CancellationTokenSource caller = new();
        var context = new ScopeContext { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() };
        var scope = ProjectScopeKey.From(context);
        var provider = new Mock<IScopeContextProvider>(MockBehavior.Strict);
        provider.Setup(item => item.GetCurrentScope()).Returns(context);
        var baselines = new Mock<IPostureBaselineHistory>(MockBehavior.Strict);
        baselines.Setup(item => item.ReadLatestAcceptanceAsync(scope, Subscription, UtcNow, caller.Token))
            .Returns(() =>
            {
                if (canceledDuring == "baseline")
                    caller.Cancel();
                return Task.FromResult<Accepted?>(null);
            });
        var ledger = new Mock<IPostureObservationLedger>(MockBehavior.Strict);
        ledger.Setup(item => item.ListAsync(scope, Subscription, UtcNow.AddDays(-90), UtcNow, 9, caller.Token))
            .Returns(() =>
            {
                if (canceledDuring == "ledger")
                    caller.Cancel();
                return Task.FromResult<IReadOnlyList<Observation>>([]);
            });

        if (canceledDuring == "before")
            caller.Cancel();
        SecureNowPostureOverview overview = new(ledger.Object, baselines.Object, provider.Object, new FakeTimeProvider(UtcNow));

        OperationCanceledException canceled = await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => overview.ReadAsync(Subscription, caller.Token));

        Assert.Equal(caller.Token, canceled.CancellationToken);
        baselines.Verify(item => item.ReadLatestAcceptanceAsync(scope, Subscription, UtcNow, caller.Token),
            canceledDuring == "before" ? Times.Never() : Times.Once());
        ledger.Verify(item => item.ListAsync(scope, Subscription, UtcNow.AddDays(-90), UtcNow, 9, caller.Token),
            canceledDuring == "ledger" ? Times.Once() : Times.Never());
    }

    [Fact]
    public async Task Incomplete_newest_rows_do_not_hide_complete_observations_in_the_fetched_sample()
    {
        Accepted baseline = Accept(Capture(80, Projection, true));
        Observation complete = Capture(9, Projection, true, Guid.NewGuid());
        Observation[] incompletes = Enumerable.Range(1, 8)
            .Select(day => Capture(day, Projection, false))
            .ToArray();
        Observation[] history = [.. incompletes, complete];

        SecureNowPostureOverview.View result = await Create(baseline, history)
            .ReadAsync(Subscription, CancellationToken.None);

        Assert.Equal("unknown", result.Comparison);
        Assert.Equal("latest-coverage-incomplete", result.Reason);
        Assert.True(result.RecentSampleLimited);
        Assert.Equal(complete.CaptureId, Assert.Single(result.CompleteObservations).CaptureId);
    }

    private static SecureNowPostureOverview Create(Accepted? baseline, IReadOnlyList<Observation> history)
    {
        var context = new ScopeContext { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() };
        var scope = ProjectScopeKey.From(context);
        var provider = new Mock<IScopeContextProvider>(MockBehavior.Strict);
        provider.Setup(item => item.GetCurrentScope()).Returns(context);
        var ledger = new Mock<IPostureObservationLedger>(MockBehavior.Strict);
        ledger.Setup(item => item.ListAsync(scope, Subscription, UtcNow.AddDays(-90), UtcNow, 9, It.IsAny<CancellationToken>()))
            .ReturnsAsync(history);
        var baselines = new Mock<IPostureBaselineHistory>(MockBehavior.Strict);
        baselines.Setup(item => item.ReadLatestAcceptanceAsync(scope, Subscription, UtcNow, It.IsAny<CancellationToken>()))
            .ReturnsAsync(baseline);
        return new(ledger.Object, baselines.Object, provider.Object, new FakeTimeProvider(UtcNow));
    }

    private static Accepted Accept(Observation observation) =>
        new(Guid.NewGuid(), observation.EffectiveUtc.AddHours(1), observation);

    private static Observation Capture(int daysAgo, string projection, bool complete, params Guid[] exposed) =>
        new(Guid.NewGuid(), Subscription, UtcNow.AddDays(-daysAgo), projection, new string('C', 64), complete,
            exposed.Select(id => new Exposure(id, [Guid.NewGuid()])).ToArray());
}

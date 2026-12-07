using ArchLucid.Application.InfraEvidence;
using ArchLucid.Core.InfraEvidence;

using static ArchLucid.Core.InfraEvidence.PostureLedger;
using static ArchLucid.Application.InfraEvidence.SecureNowPostureTrend;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class SecureNowPostureTrendTests
{
    private static readonly DateTime Start = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    private static readonly Guid Subscription = Guid.NewGuid();
    private static readonly Guid[] Assets = Enumerable.Range(0, 4).Select(_ => Guid.NewGuid()).ToArray();
    private static readonly Observation Initial = At(0, 0);
    private static readonly Accepted Baseline = new(Guid.NewGuid(), Start, Initial);

    [Fact]
    public void Gradual_changes_over_irregular_samples_report_net_rate_and_observed_persistence()
    {
        Observation latest = At(90, 3);
        var result = AtDay(90, [At(24, 1), latest, Initial, At(59, 2)], window: 90, gap: 35);
        Assert.Equal(Status.Known, result.State);
        Assert.Equal(3, result.ExposureCount);
        Assert.Equal(3, result.BaselineDelta);
        Assert.Equal(3, result.WindowDelta);
        Assert.Equal(3d / 90, result.ChangePerDay);
        Assert.Equal(TimeSpan.FromDays(66), result.ObservedAboveBaselineSpan);
        Assert.Equal(Assets.Take(3).Order(), result.NewlyExposedAssets);
    }

    [Fact]
    public void Missing_or_partial_capture_leaves_the_window_unknown_without_claiming_recovery()
    {
        var gap = AtDay(90, [Initial, At(25, 1), At(90, 2)], window: 90, gap: 35);
        Assert.Equal(Status.Known, gap.State);
        Assert.Equal(2, gap.BaselineDelta);
        Assert.Null(gap.WindowDelta);
        Assert.Null(gap.ChangePerDay);
        Assert.Equal(TimeSpan.Zero, gap.ObservedAboveBaselineSpan);
        var partial = AtDay(90, [Initial, At(90, 0) with { Complete = false }], window: 90, gap: 35);
        Assert.Equal(Status.Unknown, partial.State);
        Assert.Null(partial.BaselineDelta);
        Assert.Null(partial.ExposureCount);
        Assert.Equal(Status.Unknown, AtDay(90, [Initial, At(34, 1)], window: 90, gap: 35).State);
    }

    [Fact]
    public void Policy_or_score_revision_cannot_look_like_a_change_in_observed_exposure()
    {
        Observation latest = At(90, 3) with { ProjectionSha256 = new string('C', 64) };
        var result = AtDay(90, [Initial, latest], window: 90, gap: 35);
        Assert.Equal(Status.Incomparable, result.State);
        Assert.Equal(3, result.ExposureCount);
        Assert.Null(result.BaselineDelta);
        Assert.Empty(result.NewlyExposedAssets);
    }

    [Fact]
    public void A_new_baseline_does_not_erase_the_old_delta_and_a_reversal_breaks_persistence()
    {
        var newer = At(30, 2);
        var latest = At(90, 2);
        Observation[] history = [Initial, newer, At(60, 0), latest];
        var before = AtDay(90, history, window: 90, gap: 35);
        var after = Assess(Subscription, new(Guid.NewGuid(), Start.AddDays(31), newer), history,
            Start.AddDays(90), TimeSpan.FromDays(90), TimeSpan.FromDays(35));
        Assert.Equal(2, before.BaselineDelta);
        Assert.Equal(0, after.BaselineDelta);
        Assert.Equal(2, after.WindowDelta);
        Assert.Equal(TimeSpan.Zero, before.ObservedAboveBaselineSpan);
        Assert.Null(after.ObservedAboveBaselineSpan);
    }

    [Fact]
    public void Equal_effective_times_and_foreign_subscription_are_not_comparison_inputs()
    {
        var equal = AtDay(90, [Initial, At(90, 1), At(90, 2)], window: 90, gap: 35);
        var foreign = AtDay(90, [Initial, At(90, 3) with { SubscriptionId = Guid.NewGuid() }], window: 90, gap: 35);
        Assert.Equal(Status.Unknown, equal.State);
        Assert.Equal(Status.Unknown, foreign.State);
        Assert.Null(equal.ExposureCount);
        Assert.Null(foreign.ExposureCount);
    }

    [Fact]
    public void Assess_uses_the_shared_evaluation_window_guard()
    {
        ArgumentException error = Assert.Throws<ArgumentException>(() =>
            Assess(Subscription, Baseline, [Initial], Start, TimeSpan.Zero, TimeSpan.FromDays(1)));
        Assert.Contains("bounded window", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Unexpected_core_status_maps_to_unknown_without_throwing()
    {
        Assert.Equal(Status.Unknown, MapStatus((SecureNowPostureDeterioration.Status)42));
    }

    [Fact]
    public void Reason_tokens_normalize_snake_case_aliases_to_kebab_case()
    {
        Assert.Equal("recent-observation-missing", SecureNowPostureReasonTokens.Canonical("recent_observation_missing"));
        Assert.Equal("comparable", SecureNowPostureReasonTokens.Canonical("comparable"));
        Assert.Equal(string.Empty, SecureNowPostureReasonTokens.Canonical(null));
    }

    private static Result AtDay(int day, Observation[] history, int window, int gap) =>
        Assess(Subscription, Baseline, history, Start.AddDays(day), TimeSpan.FromDays(window), TimeSpan.FromDays(gap));

    private static Observation At(int day, int amount) => new(Guid.NewGuid(), Subscription, Start.AddDays(day),
        new string('A', 64), new string('B', 64), true, Assets.Take(amount).Select(id => new Exposure(id, [Guid.NewGuid()])).ToArray());
}

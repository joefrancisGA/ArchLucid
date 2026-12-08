using ArchLucid.Core.InfraEvidence;

using FluentAssertions;

using static ArchLucid.Core.InfraEvidence.PostureLedger;
using static ArchLucid.Core.InfraEvidence.SecureNowPostureDeterioration;

namespace ArchLucid.Core.Tests.InfraEvidence;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class SecureNowPostureDeteriorationTests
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
        result.State.Should().Be(Status.Known);
        result.AbsoluteExposure.Should().Be(3);
        result.BaselineDelta.Should().Be(3);
        result.WindowDelta.Should().Be(3);
        result.ChangePerDay.Should().Be(3d / 90);
        result.ObservedAboveBaselineSpan.Should().Be(TimeSpan.FromDays(66));
        result.NewlyExposedAssets.Should().Equal(Assets.Take(3).Order());
        result.ResolvedAssets.Should().BeEmpty();
        result.SustainedAboveBaseline.Should().BeTrue();
    }

    [Fact]
    public void Replacement_churn_reports_resolved_assets_separately_from_net_delta()
    {
        Guid retained = Assets[0];
        Guid dropped = Assets[1];
        Guid added = Assets[2];
        Observation baselineObservation = new(Guid.NewGuid(), Subscription, Start, new string('A', 64), new string('B', 64),
            true, [Exposure(retained), Exposure(dropped)]);
        Accepted baseline = new(Guid.NewGuid(), Start, baselineObservation);
        Observation latest = new(Guid.NewGuid(), Subscription, Start.AddDays(30), new string('A', 64), new string('B', 64),
            true, [Exposure(retained), Exposure(added)]);

        Result result = Evaluate(Subscription, baseline, [baselineObservation, latest], Start.AddDays(30),
            TimeSpan.FromDays(90), TimeSpan.FromDays(35));

        result.State.Should().Be(Status.Known);
        result.BaselineDelta.Should().Be(0);
        result.NewlyExposedAssets.Should().Equal([added]);
        result.ResolvedAssets.Should().Equal([dropped]);
    }

    [Fact]
    public void Evidenced_critical_new_exposure_is_counted_without_inferring_criticality_from_severity()
    {
        Guid critical = Assets[3];
        Exposure criticalExposure = new(critical, [Guid.NewGuid()], CriticalityMethodId: "tier-v1",
            CriticalityValue: "critical");
        Observation baselineObservation = At(0, 0);
        Accepted baseline = new(Guid.NewGuid(), Start, baselineObservation);
        Observation latest = new(Guid.NewGuid(), Subscription, Start.AddDays(14), new string('A', 64), new string('B', 64),
            true, [.. baselineObservation.Exposures, criticalExposure]);

        Result result = Evaluate(Subscription, baseline, [baselineObservation, latest], Start.AddDays(14),
            TimeSpan.FromDays(90), TimeSpan.FromDays(35));

        result.NewlyExposedCriticalAssets.Should().Equal([critical]);
    }

    [Fact]
    public void Missing_or_partial_capture_leaves_the_window_unknown_without_claiming_recovery()
    {
        var gap = AtDay(90, [Initial, At(25, 1), At(90, 2)], window: 90, gap: 35);
        gap.State.Should().Be(Status.Known);
        gap.BaselineDelta.Should().Be(2);
        gap.WindowDelta.Should().BeNull();
        gap.ChangePerDay.Should().BeNull();
        gap.ObservedAboveBaselineSpan.Should().Be(TimeSpan.Zero);

        var partial = AtDay(90, [Initial, At(90, 0) with { Complete = false }], window: 90, gap: 35);
        partial.State.Should().Be(Status.Unknown);
        partial.BaselineDelta.Should().BeNull();
        partial.AbsoluteExposure.Should().BeNull();
        AtDay(90, [Initial, At(34, 1)], window: 90, gap: 35).State.Should().Be(Status.Unknown);
    }

    [Fact]
    public void Policy_or_score_revision_cannot_look_like_a_change_in_observed_exposure()
    {
        Observation latest = At(90, 3) with { ProjectionSha256 = new string('C', 64) };
        var result = AtDay(90, [Initial, latest], window: 90, gap: 35);
        result.State.Should().Be(Status.Incomparable);
        result.Reason.Should().Be("projection-changed");
        result.AbsoluteExposure.Should().Be(3);
        result.BaselineDelta.Should().BeNull();
        result.NewlyExposedAssets.Should().BeEmpty();
    }

    [Fact]
    public void Ledger_pair_classifier_maps_integrity_and_same_day_ambiguous_baseline_without_deltas()
    {
        Observation sameCaptureConflict = Initial with { EvidenceSha256 = new string('E', 64) };
        Accepted conflictBaseline = new(Guid.NewGuid(), Start, sameCaptureConflict);
        Result integrity = Evaluate(Subscription, conflictBaseline, [Initial], Start.AddDays(1),
            TimeSpan.FromDays(30), TimeSpan.FromDays(7));
        integrity.State.Should().Be(Status.Unknown);
        integrity.Reason.Should().Be("integrity-conflict");
        integrity.BaselineDelta.Should().BeNull();

        Observation sameDayDifferentCapture = At(0, 1);
        Result ambiguous = Evaluate(Subscription, Baseline, [sameDayDifferentCapture], Start.AddDays(1),
            TimeSpan.FromDays(1), TimeSpan.FromDays(1));
        ambiguous.State.Should().Be(Status.Unknown);
        ambiguous.Reason.Should().Be("baseline-observation-ambiguous");
        ambiguous.BaselineDelta.Should().BeNull();
    }

    [Fact]
    public void A_new_baseline_does_not_erase_the_old_delta_and_a_reversal_breaks_persistence()
    {
        var newer = At(30, 2);
        var latest = At(90, 2);
        Observation[] history = [Initial, newer, At(60, 0), latest];
        var before = AtDay(90, history, window: 90, gap: 35);
        var after = Evaluate(Subscription, new(Guid.NewGuid(), Start.AddDays(31), newer), history,
            Start.AddDays(90), TimeSpan.FromDays(90), TimeSpan.FromDays(35));
        before.BaselineDelta.Should().Be(2);
        after.BaselineDelta.Should().Be(0);
        after.WindowDelta.Should().Be(2);
        before.ObservedAboveBaselineSpan.Should().Be(TimeSpan.Zero);
        after.ObservedAboveBaselineSpan.Should().BeNull();
    }

    [Fact]
    public void Equal_effective_times_and_foreign_subscription_are_not_comparison_inputs()
    {
        var equal = AtDay(90, [Initial, At(90, 1), At(90, 2)], window: 90, gap: 35);
        var foreign = AtDay(90, [Initial, At(90, 3) with { SubscriptionId = Guid.NewGuid() }], window: 90, gap: 35);
        equal.State.Should().Be(Status.Unknown);
        foreign.State.Should().Be(Status.Unknown);
        equal.AbsoluteExposure.Should().BeNull();
        foreign.AbsoluteExposure.Should().BeNull();
    }

    [Fact]
    public void Unbounded_window_is_rejected_before_comparison()
    {
        Action act = () => ValidateEvaluationWindow(Start, TimeSpan.FromDays(731), TimeSpan.FromDays(1));

        act.Should().Throw<ArgumentException>()
            .WithMessage("Provide a UTC evaluation time and a bounded window and observation gap.");
    }

    private static Result AtDay(int day, Observation[] history, int window, int gap) =>
        Evaluate(Subscription, Baseline, history, Start.AddDays(day), TimeSpan.FromDays(window), TimeSpan.FromDays(gap));

    private static Exposure Exposure(Guid assetId) => new(assetId, [Guid.NewGuid()]);

    private static Observation At(int day, int amount) => new(Guid.NewGuid(), Subscription, Start.AddDays(day),
        new string('A', 64), new string('B', 64), true,
        Assets.Take(amount).Select(id => new Exposure(id, [Guid.NewGuid()])).ToArray());
}
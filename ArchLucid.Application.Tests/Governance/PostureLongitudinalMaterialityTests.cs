using ArchLucid.Application.Governance;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.Tests.Governance;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class PostureLongitudinalMaterialityTests
{
    private static readonly ProjectScopeKey Scope = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
    private static readonly DateTimeOffset Now = new(2026, 12, 7, 4, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Individually_subthreshold_point_signals_can_jointly_cross_a_rolling_window_threshold()
    {
        PostureAlertPreview.Policy policy = new(
            Scope,
            "rev-1",
            "model-1",
            50,
            10,
            TimeSpan.FromHours(2),
            WindowDeltaThreshold: 3);
        PostureAlertPreview.Observation signal = Observation(
            absolute: 4,
            baselineDelta: 2,
            windowDelta: 3,
            observedUtc: Now.AddMinutes(-5));
        PostureAlertPreview.Decision decision = PostureAlertPreview.Evaluate(Scope, policy, signal, null, Now);

        Assert.Equal(PostureAlertPreview.Outcome.WouldNotify, decision.State);
        Assert.Equal("materiality-threshold-met", decision.Reason);
    }

    [Fact]
    public void Open_episodes_do_not_recover_when_a_configured_longitudinal_measure_is_unknown()
    {
        PostureAlertPreview.Policy policy = new(
            Scope,
            "rev-1",
            "model-1",
            50,
            10,
            TimeSpan.FromHours(2),
            WindowDeltaThreshold: 3);
        PostureAlertPreview.Observation opened = Observation(
            absolute: 5,
            baselineDelta: 5,
            windowDelta: 4,
            observedUtc: Now.AddMinutes(-40));
        PostureAlertPreview.Episode episode = new(
            Scope,
            opened.SubjectKey,
            policy.Revision,
            opened.EvidenceId,
            opened.ObservedUtc,
            Open: true,
            CriticalAlreadyNotified: false);
        PostureAlertPreview.Observation recoveredPointOnly = Observation(
            absolute: 1,
            baselineDelta: 1,
            windowDelta: null,
            observedUtc: Now.AddMinutes(-10));
        PostureAlertPreview.Decision suppressed = PostureAlertPreview.Evaluate(
            Scope,
            policy,
            recoveredPointOnly,
            episode,
            Now);

        Assert.Equal(PostureAlertPreview.Outcome.SuppressDuplicate, suppressed.State);
        Assert.Equal("longitudinal-signal-incomplete-for-recovery", suppressed.Reason);
    }

    [Fact]
    public void Persistence_and_rate_thresholds_open_material_episodes_without_duplicate_flapping_notices()
    {
        PostureAlertPreview.Policy policy = new(
            Scope,
            "rev-1",
            "model-1",
            50,
            50,
            TimeSpan.FromHours(2),
            ChangePerDayThreshold: 0.05,
            MinObservedAboveBaseline: TimeSpan.FromDays(7));
        PostureAlertPreview.Observation signal = Observation(
            absolute: 6,
            baselineDelta: 4,
            windowDelta: 2,
            changePerDay: 0.06,
            observedAboveBaseline: TimeSpan.FromDays(10),
            observedUtc: Now.AddMinutes(-50));
        PostureAlertPreview.Decision opened = PostureAlertPreview.Evaluate(Scope, policy, signal, null, Now);

        Assert.Equal(PostureAlertPreview.Outcome.WouldNotify, opened.State);

        PostureAlertPreview.Episode episode = new(
            Scope,
            signal.SubjectKey,
            policy.Revision,
            signal.EvidenceId,
            signal.ObservedUtc,
            Open: true,
            CriticalAlreadyNotified: false);
        PostureAlertPreview.Observation flap = signal with
        {
            EvidenceId = Guid.NewGuid(),
            ObservedUtc = Now.AddMinutes(-30),
            AbsoluteExposure = 7,
            BaselineDelta = 5,
            ChangePerDay = 0.07,
        };

        Assert.Equal(
            PostureAlertPreview.Outcome.SuppressDuplicate,
            PostureAlertPreview.Evaluate(Scope, policy, flap, episode, Now).State);

        PostureAlertPreview.Observation recovered = flap with
        {
            EvidenceId = Guid.NewGuid(),
            ObservedUtc = Now.AddMinutes(-10),
            AbsoluteExposure = 1,
            BaselineDelta = 0,
            WindowDelta = 0,
            ChangePerDay = 0,
            ObservedAboveBaselineSpan = TimeSpan.Zero,
        };

        Assert.Equal(
            PostureAlertPreview.Outcome.WouldRecover,
            PostureAlertPreview.Evaluate(Scope, policy, recovered, episode, Now).State);
    }

    [Fact]
    public void Confirmed_critical_still_escalates_when_absolute_and_baseline_thresholds_are_unreachable()
    {
        PostureAlertPreview.Policy policy = new(Scope, "rev-1", "model-1", 100, 100, TimeSpan.FromHours(1));
        PostureAlertPreview.Observation critical = Observation(
            absolute: 1,
            baselineDelta: 0,
            windowDelta: null,
            confirmedCritical: true,
            observedUtc: Now.AddMinutes(-5));

        Assert.Equal(
            PostureAlertPreview.Outcome.WouldNotify,
            PostureAlertPreview.Evaluate(Scope, policy, critical, null, Now).State);
        Assert.Equal(
            "confirmed-critical-escalation",
            PostureAlertPreview.Evaluate(Scope, policy, critical, null, Now).Reason);
    }

    private static PostureAlertPreview.Observation Observation(
        int absolute,
        int baselineDelta,
        int? windowDelta = 0,
        double? changePerDay = null,
        TimeSpan? observedAboveBaseline = null,
        bool confirmedCritical = false,
        DateTimeOffset? observedUtc = null) =>
        new(
            Scope,
            "subject-a",
            "rev-1",
            "model-1",
            Guid.NewGuid(),
            observedUtc ?? Now.AddMinutes(-5),
            true,
            absolute,
            baselineDelta,
            confirmedCritical,
            windowDelta,
            changePerDay,
            observedAboveBaseline);
}

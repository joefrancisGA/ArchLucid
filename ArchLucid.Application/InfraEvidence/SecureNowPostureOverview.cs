using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.InfraEvidence;

/// <summary>Bounded, aggregate read for the SecureNow operator preview. Does not expose path or asset identities.</summary>
public sealed class SecureNowPostureOverview(IPostureObservationLedger ledger, IPostureBaselineHistory baselines,
    IScopeContextProvider scopes, TimeProvider time)
{
    private const int MaxDisplayedObservations = 8;
    private static readonly TimeSpan Lookback = SecureNowPostureEvaluationDefaults.LookbackWindow;
    private static readonly TimeSpan MaxObservationAge = SecureNowPostureEvaluationDefaults.MaxObservationAge;

    public sealed record Observation(Guid CaptureId, DateTime ObservedUtc, string ProjectionSha256,
        int IntendedExposureCount);

    public sealed record Baseline(Guid DesignationId, DateTime AcceptedUtc, DateTime ObservedUtc,
        int IntendedExposureCount);

    public sealed record View(string Comparison, string Reason, Baseline? AcceptedBaseline, int? LatestIntendedExposureCount,
        int? BaselineDelta, int? NewlyExposedCount, int? NewlyResolvedCount, int? NewlyExposedCriticalCount,
        int? RollingWindowDelta, double? ChangePerDay, int? ObservedAboveBaselineDays, bool? SustainedAboveBaseline,
        bool RecentSampleLimited, IReadOnlyList<Observation> CompleteObservations,
        SecureNowOperatorDecisionFollowUpComposer.FollowUp? OperatorDecisionFollowUp = null);

    public async Task<View> ReadAsync(Guid subscriptionId, CancellationToken ct)
    {
        if (subscriptionId == Guid.Empty)
            throw new ArgumentException("An exact subscription is required.", nameof(subscriptionId));

        ct.ThrowIfCancellationRequested();
        var scope = ProjectScopeKey.From(scopes.GetCurrentScope());
        DateTime now = time.GetUtcNow().UtcDateTime;
        var accepted = await baselines.ReadLatestAcceptanceAsync(scope, subscriptionId, now, ct);
        ct.ThrowIfCancellationRequested();
        var recent = await ledger.ListAsync(scope, subscriptionId, now - Lookback, now, MaxDisplayedObservations + 1, ct);
        ct.ThrowIfCancellationRequested();
        if (recent.Count > MaxDisplayedObservations + 1 || recent.Any(item => item.SubscriptionId != subscriptionId) ||
            (accepted is not null && accepted.Observation.SubscriptionId != subscriptionId))
            return new("unknown", SecureNowPostureReasonTokens.Canonical("observation-history-unbounded-or-foreign"),
                null, null, null, null, null, null, null, null, null, null, false, [], null);

        var validBaseline = accepted is not null && accepted.AcceptedUtc <= now &&
            accepted.Observation.EffectiveUtc <= accepted.AcceptedUtc && accepted.Observation.Complete ? accepted : null;
        var history = recent.Where(item => item.EffectiveUtc <= now).ToArray();
        // The existing evaluator only uses the newest timestamp group for its baseline delta. The UI
        // does not expose rolling-window values from this bounded sample.
        var comparison = SecureNowPostureTrend.Assess(subscriptionId, validBaseline, history, now, Lookback, MaxObservationAge);
        string state = comparison.State switch
        {
            SecureNowPostureTrend.Status.Known => "known",
            SecureNowPostureTrend.Status.Incomparable => "incomparable",
            _ => "unknown",
        };
        var baseline = validBaseline is null ? null : new Baseline(validBaseline.DesignationId, validBaseline.AcceptedUtc,
            validBaseline.Observation.EffectiveUtc, validBaseline.Observation.Exposures.Length);
        // Incomplete rows must not consume display slots. Operators adopt baselines from this
        // complete list, and the extra fetched row is part of the recent sample.
        Observation[] candidates = history
            .Where(item => item.Complete)
            .Take(MaxDisplayedObservations)
            .Select(item => new Observation(item.CaptureId, item.EffectiveUtc, item.ProjectionSha256, item.Exposures.Length))
            .ToArray();
        string reason = SecureNowPostureReasonTokens.Canonical(comparison.Reason);
        bool known = comparison.State == SecureNowPostureTrend.Status.Known;
        int? observedDays = known && comparison.ObservedAboveBaselineSpan is { } span
            ? (int)Math.Floor(span.TotalDays)
            : null;

        PostureLedger.Observation? latestIncomplete = history.FirstOrDefault(item => !item.Complete && item.EffectiveUtc <= now);
        SecureNowOperatorDecisionFollowUpComposer.FollowUp followUp = SecureNowOperatorDecisionFollowUpComposer.Compose(
            history.Where(item => item.Complete).ToArray(), latestIncomplete);

        return new(state, reason, baseline, comparison.ExposureCount, comparison.BaselineDelta,
            known ? comparison.NewlyExposedAssets.Length : null,
            known ? comparison.ResolvedAssets.Length : null,
            known ? comparison.NewlyExposedCriticalAssets.Length : null,
            known ? comparison.WindowDelta : null,
            known ? comparison.ChangePerDay : null,
            observedDays,
            known ? comparison.SustainedAboveBaseline : null,
            history.Length > MaxDisplayedObservations, candidates, followUp);
    }
}

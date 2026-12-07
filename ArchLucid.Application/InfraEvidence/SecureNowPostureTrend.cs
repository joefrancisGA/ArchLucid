using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;

using static ArchLucid.Core.InfraEvidence.PostureLedger;

namespace ArchLucid.Application.InfraEvidence;

/// <summary>Read-only longitudinal assessment of the receipt-bound intended-exposure asset count.</summary>
public sealed class SecureNowPostureTrend(IPostureObservationLedger ledger, IScopeContextProvider scopes)
{
    public enum Status { Known, Unknown, Incomparable }

    public sealed record Result(Status State, string Reason, Guid? LatestCapture, Guid? BaselineDesignation,
        int? ExposureCount, int? BaselineDelta, int? WindowDelta, double? ChangePerDay,
        TimeSpan? ObservedAboveBaselineSpan, Guid[] NewlyExposedAssets);

    internal sealed record ScopedResult(Result Trend, ProjectScopeKey Scope, Guid SubscriptionId,
        DateTime? ObservedUtc, string? ProjectionSha256);

    public async Task<Result> ReadAsync(Guid subscriptionId, Guid designation, DateTime asOfUtc,
        TimeSpan window, TimeSpan maxGap, CancellationToken ct) =>
        (await ReadScopedAsync(subscriptionId, designation, asOfUtc, window, maxGap, ct)).Trend;

    internal async Task<ScopedResult> ReadScopedAsync(Guid subscriptionId, Guid designation, DateTime asOfUtc,
        TimeSpan window, TimeSpan maxGap, CancellationToken ct)
    {
        Validate(asOfUtc, window, maxGap);
        ProjectScopeKey scope = ProjectScopeKey.From(scopes.GetCurrentScope());
        var baseline = await ledger.ReadAcceptanceAsync(scope, subscriptionId, designation, ct);
        var observations = await ledger.ListAsync(scope, subscriptionId, asOfUtc - window - maxGap,
            asOfUtc, MaxObservations, ct);
        Result trend = AssessCore(subscriptionId, baseline, observations, asOfUtc, window, maxGap, out var latest);
        return new(trend, scope, subscriptionId, latest?.EffectiveUtc, latest?.ProjectionSha256);
    }

    internal static Result Assess(Guid subscription, Accepted? accepted, IReadOnlyList<Observation> history,
        DateTime asOfUtc, TimeSpan window, TimeSpan maxGap)
    {
        Validate(asOfUtc, window, maxGap);
        return AssessCore(subscription, accepted, history, asOfUtc, window, maxGap, out _);
    }

    private static Result AssessCore(Guid subscription, Accepted? accepted, IReadOnlyList<Observation> history,
        DateTime asOfUtc, TimeSpan window, TimeSpan maxGap, out Observation? comparableObservation)
    {
        comparableObservation = null;
        ArgumentNullException.ThrowIfNull(history);
        if (subscription == Guid.Empty)
            throw new ArgumentException("An exact subscription is required.", nameof(subscription));

        Guid? designation = accepted?.DesignationId;
        if (history.Count >= MaxObservations || history.Any(item => item.SubscriptionId != subscription) ||
            (accepted is not null && accepted.Observation.SubscriptionId != subscription))
            return Unavailable(Status.Unknown, "observation_history_unbounded_or_foreign", null, designation);
        var ordered = history.Where(item => item.EffectiveUtc <= asOfUtc)
            .GroupBy(item => item.EffectiveUtc).OrderByDescending(group => group.Key).ToArray();
        if (ordered.Length == 0 || asOfUtc - ordered[0].Key > maxGap)
            return Unavailable(Status.Unknown, "recent_observation_missing", null, designation);
        if (ordered[0].Count() != 1)
            return Unavailable(Status.Unknown, "latest_observation_ambiguous", null, designation);
        Observation latest = ordered[0].Single();
        if (!latest.Complete)
            return Unavailable(Status.Unknown, "latest_coverage_incomplete", latest.CaptureId, designation);

        int count = latest.Exposures.Length;
        if (accepted is null || accepted.AcceptedUtc > asOfUtc ||
            accepted.Observation.EffectiveUtc > latest.EffectiveUtc || !accepted.Observation.Complete)
            return Unavailable(Status.Unknown, "accepted_baseline_unavailable", latest.CaptureId, designation, count);
        Observation baseline = accepted.Observation;
        switch (PostureObservationComparability.ClassifyLedgerPair(baseline, latest))
        {
            case "incomparable_projection":
                return Unavailable(Status.Incomparable, "projection_changed", latest.CaptureId, designation, count);
            case "incomparable_scope":
                return Unavailable(Status.Incomparable, "incomparable_scope", latest.CaptureId, designation, count);
            case "unknown":
                return Unavailable(Status.Unknown, "observation_comparison_unknown", latest.CaptureId, designation, count);
            case "integrity_conflict":
                return Unavailable(Status.Unknown, "integrity_conflict", latest.CaptureId, designation, count);
            case "no_forward_transition" when baseline.EffectiveUtc == latest.EffectiveUtc &&
                baseline.CaptureId != latest.CaptureId:
                return Unavailable(Status.Unknown, "baseline_observation_ambiguous", latest.CaptureId, designation, count);
            case "no_forward_transition":
                return Unavailable(Status.Unknown, "no_forward_transition", latest.CaptureId, designation, count);
            case "duplicate":
            case "comparison_eligible":
                break;
            default:
                return Unavailable(Status.Unknown, "observation_comparison_unknown", latest.CaptureId, designation, count);
        }

        var comparable = new List<Observation> { latest };
        foreach (var group in ordered.Skip(1))
        {
            if (group.Count() != 1 || comparable[^1].EffectiveUtc - group.Key > maxGap)
                break;
            Observation previous = group.Single();
            if (!previous.Complete || previous.ProjectionSha256 != latest.ProjectionSha256)
                break;
            comparable.Add(previous);
        }

        Observation? anchor = comparable.FirstOrDefault(item => item.EffectiveUtc <= asOfUtc - window);
        // Two actually observed points, with continuous bounded sampling between them. No interpolation.
        bool hasWindow = anchor is not null && anchor.EffectiveUtc < latest.EffectiveUtc;
        int? windowDelta = hasWindow ? count - anchor!.Exposures.Length : null;
        double? rate = windowDelta is { } movement
            ? movement / (latest.EffectiveUtc - anchor!.EffectiveUtc).TotalDays : null;

        int delta = count - baseline.Exposures.Length;
        var oldAssets = baseline.Exposures.Select(item => item.AssetId).ToHashSet();
        Guid[] newlyExposed = latest.Exposures.Select(item => item.AssetId).Where(id => !oldAssets.Contains(id)).Order().ToArray();
        TimeSpan? observedSpan = delta <= 0 ? null : latest.EffectiveUtc - comparable.TakeWhile(item =>
            item.EffectiveUtc >= baseline.EffectiveUtc && item.Exposures.Length > baseline.Exposures.Length).Last().EffectiveUtc;

        comparableObservation = latest;
        return new(Status.Known, hasWindow ? "comparable" : "window_coverage_unavailable", latest.CaptureId, designation,
            count, delta, windowDelta, rate, observedSpan, newlyExposed);
    }

    private static Result Unavailable(Status state, string reason, Guid? capture, Guid? designation, int? count = null) =>
        new(state, reason, capture, designation, count, null, null, null, null, []);

    private static void Validate(DateTime asOfUtc, TimeSpan window, TimeSpan maxGap)
    {
        if (asOfUtc.Kind != DateTimeKind.Utc || window <= TimeSpan.Zero || window > TimeSpan.FromDays(730) ||
            maxGap <= TimeSpan.Zero || maxGap > window || asOfUtc.Ticks < window.Ticks + maxGap.Ticks)
            throw new ArgumentException("Provide a UTC evaluation time and a bounded window and observation gap.");
    }
}

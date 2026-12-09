namespace ArchLucid.Core.InfraEvidence;

/// <summary>Offline, evidence-bound longitudinal intended-exposure measures. Counts are not risk scores.</summary>
public static class SecureNowPostureDeterioration
{
    public enum Status { Known, Unknown, Incomparable }

    public sealed record Result(Status State, string Reason, Guid? LatestCapture, Guid? BaselineDesignation,
        int? AbsoluteExposure, int? BaselineDelta, int? WindowDelta, double? ChangePerDay,
        TimeSpan? ObservedAboveBaselineSpan, Guid[] NewlyExposedAssets, Guid[] ResolvedAssets,
        Guid[] NewlyExposedCriticalAssets, bool SustainedAboveBaseline);

    public static Result Evaluate(Guid subscription, PostureLedger.Accepted? accepted,
        IReadOnlyList<PostureLedger.Observation> history, DateTime asOfUtc, TimeSpan window, TimeSpan maxGap)
    {
        ArgumentNullException.ThrowIfNull(history);
        ValidateEvaluationWindow(asOfUtc, window, maxGap);
        if (subscription == Guid.Empty)
            throw new ArgumentException("An exact subscription is required.", nameof(subscription));

        Guid? designation = accepted?.DesignationId;
        if (history.Count >= PostureLedger.MaxObservations || history.Any(item => item.SubscriptionId != subscription) ||
            (accepted is not null && accepted.Observation.SubscriptionId != subscription))
            return Unavailable(Status.Unknown, "observation-history-unbounded-or-foreign", null, designation);

        (DateTime EffectiveUtc, PostureLedger.Observation[] Rows)[] ordered = history
            .Where(item => item.EffectiveUtc <= asOfUtc)
            .GroupBy(item => item.EffectiveUtc)
            .OrderByDescending(group => group.Key)
            .Select(group => (group.Key, group.ToArray()))
            .ToArray();

        if (ordered.Length == 0 || asOfUtc - ordered[0].EffectiveUtc > maxGap)
            return Unavailable(Status.Unknown, "recent-observation-missing", null, designation);

        PostureLedger.Observation[] latestRows = ordered[0].Rows;

        if (latestRows.Length != 1)
            return Unavailable(Status.Unknown, "latest-observation-ambiguous", null, designation);

        PostureLedger.Observation latest = latestRows[0];
        if (!latest.Complete)
            return Unavailable(Status.Unknown, "latest-coverage-incomplete", latest.CaptureId, designation);

        int count = latest.Exposures.Length;
        if (accepted is null || accepted.AcceptedUtc > asOfUtc ||
            accepted.Observation.EffectiveUtc > latest.EffectiveUtc || !accepted.Observation.Complete)
            return Unavailable(Status.Unknown, "accepted-baseline-unavailable", latest.CaptureId, designation, count);

        PostureLedger.Observation baseline = accepted.Observation;

        // FND-126: reuse Core ledger-pair classifier (projection/scope/integrity/forwardness) instead of SHA-only checks.
        switch (PostureObservationComparability.ClassifyLedgerPair(baseline, latest))
        {
            case "incomparable_projection":
                return Unavailable(Status.Incomparable, "projection-changed", latest.CaptureId, designation, count);
            case "incomparable_scope":
                return Unavailable(Status.Incomparable, "incomparable-scope", latest.CaptureId, designation, count);
            case "unknown":
                return Unavailable(Status.Unknown, "observation-comparison-unknown", latest.CaptureId, designation, count);
            case "integrity_conflict":
                return Unavailable(Status.Unknown, "integrity-conflict", latest.CaptureId, designation, count);
            case "no_forward_transition" when baseline.EffectiveUtc == latest.EffectiveUtc &&
                baseline.CaptureId != latest.CaptureId:
                return Unavailable(Status.Unknown, "baseline-observation-ambiguous", latest.CaptureId, designation, count);
            case "no_forward_transition":
                return Unavailable(Status.Unknown, "no-forward-transition", latest.CaptureId, designation, count);
            case "duplicate":
            case "comparison_eligible":
                break;
            default:
                return Unavailable(Status.Unknown, "observation-comparison-unknown", latest.CaptureId, designation, count);
        }

        var comparable = new List<PostureLedger.Observation> { latest };
        foreach ((DateTime effectiveUtc, PostureLedger.Observation[] rows) in ordered.Skip(1))
        {
            if (rows.Length != 1 || comparable[^1].EffectiveUtc - effectiveUtc > maxGap)
                break;
            PostureLedger.Observation previous = rows[0];
            if (!previous.Complete || previous.ProjectionSha256 != latest.ProjectionSha256)
                break;
            comparable.Add(previous);
        }

        PostureLedger.Observation? anchor = comparable.FirstOrDefault(item => item.EffectiveUtc <= asOfUtc - window);
        bool hasWindow = anchor is not null && anchor.EffectiveUtc < latest.EffectiveUtc;
        int? windowDelta = hasWindow ? count - anchor!.Exposures.Length : null;
        double? rate = windowDelta is { } movement
            ? movement / (latest.EffectiveUtc - anchor!.EffectiveUtc).TotalDays
            : null;

        int delta = count - baseline.Exposures.Length;
        PostureExposureAssetDelta.Result assetDelta = PostureExposureAssetDelta.Compare(baseline.Exposures, latest.Exposures);
        Guid[] newlyExposed = assetDelta.NewlyExposed;
        Guid[] resolved = assetDelta.Resolved;
        TimeSpan? observedSpan = delta <= 0 ? null : latest.EffectiveUtc - comparable.TakeWhile(item =>
            item.EffectiveUtc >= baseline.EffectiveUtc && item.Exposures.Length > baseline.Exposures.Length).Last()
            .EffectiveUtc;
        bool sustained = delta > 0 && windowDelta is > 0 && observedSpan is { } span &&
            span >= SecureNowPostureEvaluationDefaults.MinSustainedAboveBaselineSpan;

        return new(Status.Known, hasWindow ? "comparable" : "window-coverage-unavailable", latest.CaptureId, designation,
            count, delta, windowDelta, rate, observedSpan, newlyExposed, resolved, assetDelta.NewlyExposedCritical,
            sustained);
    }

    private static Result Unavailable(Status state, string reason, Guid? capture, Guid? designation, int? count = null) =>
        new(state, reason, capture, designation, count, null, null, null, null, [], [], [], false);

    public static void ValidateEvaluationWindow(DateTime asOfUtc, TimeSpan window, TimeSpan maxGap)
    {
        if (asOfUtc.Kind != DateTimeKind.Utc || window <= TimeSpan.Zero || window > TimeSpan.FromDays(730) ||
            maxGap <= TimeSpan.Zero || maxGap > window || asOfUtc.Ticks < window.Ticks + maxGap.Ticks)
            throw new ArgumentException("Provide a UTC evaluation time and a bounded window and observation gap.");
    }
}
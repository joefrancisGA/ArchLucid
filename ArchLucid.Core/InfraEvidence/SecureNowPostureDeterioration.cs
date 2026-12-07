namespace ArchLucid.Core.InfraEvidence;

/// <summary>Offline, evidence-bound longitudinal intended-exposure measures. Counts are not risk scores.</summary>
public static class SecureNowPostureDeterioration
{
    public enum Status { Known, Unknown, Incomparable }

    public sealed record Result(Status State, string Reason, Guid? LatestCapture, Guid? BaselineDesignation,
        int? AbsoluteExposure, int? BaselineDelta, int? WindowDelta, double? ChangePerDay,
        TimeSpan? ObservedAboveBaselineSpan, Guid[] NewlyExposedAssets);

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
            return Unavailable(Status.Unknown, "observation_history_unbounded_or_foreign", null, designation);

        (DateTime EffectiveUtc, PostureLedger.Observation[] Rows)[] ordered = history
            .Where(item => item.EffectiveUtc <= asOfUtc)
            .GroupBy(item => item.EffectiveUtc)
            .OrderByDescending(group => group.Key)
            .Select(group => (group.Key, group.ToArray()))
            .ToArray();

        if (ordered.Length == 0 || asOfUtc - ordered[0].EffectiveUtc > maxGap)
            return Unavailable(Status.Unknown, "recent_observation_missing", null, designation);

        PostureLedger.Observation[] latestRows = ordered[0].Rows;

        if (latestRows.Length != 1)
            return Unavailable(Status.Unknown, "latest_observation_ambiguous", null, designation);

        PostureLedger.Observation latest = latestRows[0];
        if (!latest.Complete)
            return Unavailable(Status.Unknown, "latest_coverage_incomplete", latest.CaptureId, designation);

        int count = latest.Exposures.Length;
        if (accepted is null || accepted.AcceptedUtc > asOfUtc ||
            accepted.Observation.EffectiveUtc > latest.EffectiveUtc || !accepted.Observation.Complete)
            return Unavailable(Status.Unknown, "accepted_baseline_unavailable", latest.CaptureId, designation, count);

        PostureLedger.Observation baseline = accepted.Observation;
        if (latest.ProjectionSha256 != baseline.ProjectionSha256)
            return Unavailable(Status.Incomparable, "projection_changed", latest.CaptureId, designation, count);
        if (baseline.EffectiveUtc == latest.EffectiveUtc && baseline.CaptureId != latest.CaptureId)
            return Unavailable(Status.Unknown, "baseline_observation_ambiguous", latest.CaptureId, designation, count);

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
        var oldAssets = baseline.Exposures.Select(item => item.AssetId).ToHashSet();
        Guid[] newlyExposed = latest.Exposures.Select(item => item.AssetId).Where(id => !oldAssets.Contains(id))
            .Order().ToArray();
        TimeSpan? observedSpan = delta <= 0 ? null : latest.EffectiveUtc - comparable.TakeWhile(item =>
            item.EffectiveUtc >= baseline.EffectiveUtc && item.Exposures.Length > baseline.Exposures.Length).Last()
            .EffectiveUtc;

        return new(Status.Known, hasWindow ? "comparable" : "window_coverage_unavailable", latest.CaptureId, designation,
            count, delta, windowDelta, rate, observedSpan, newlyExposed);
    }

    private static Result Unavailable(Status state, string reason, Guid? capture, Guid? designation, int? count = null) =>
        new(state, reason, capture, designation, count, null, null, null, null, []);

    public static void ValidateEvaluationWindow(DateTime asOfUtc, TimeSpan window, TimeSpan maxGap)
    {
        if (asOfUtc.Kind != DateTimeKind.Utc || window <= TimeSpan.Zero || window > TimeSpan.FromDays(730) ||
            maxGap <= TimeSpan.Zero || maxGap > window || asOfUtc.Ticks < window.Ticks + maxGap.Ticks)
            throw new ArgumentException("Provide a UTC evaluation time and a bounded window and observation gap.");
    }
}
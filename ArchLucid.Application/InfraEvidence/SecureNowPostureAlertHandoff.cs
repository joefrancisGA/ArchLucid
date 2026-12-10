using ArchLucid.Application.Governance;
using ArchLucid.Core.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence;

/// <summary>Adapts a scoped ledger trend into the shadow evaluator, with thresholds in distinct exposed assets.</summary>
internal static class SecureNowPostureAlertHandoff
{
    internal static PostureAlertPreview.Decision Evaluate(SecureNowPostureTrend.ScopedResult assessment,
        PostureAlertPreview.Policy policy, PostureAlertPreview.Episode? previous, DateTimeOffset nowUtc)
    {
        var trend = assessment.Trend;
        if (trend.State != SecureNowPostureTrend.Status.Known)
            return new(PostureAlertPreview.Outcome.Unknown, trend.Reason);

        if (trend.LatestCapture is not { } capture || capture == Guid.Empty ||
            trend.BaselineDesignation is not { } baseline || baseline == Guid.Empty ||
            assessment.SubscriptionId == Guid.Empty ||
            assessment.ObservedUtc is not { Kind: DateTimeKind.Utc } observed ||
            assessment.ProjectionSha256 is not { } projection || !PostureLedger.IsSha256(projection) ||
            trend.ExposureCount is not { } exposure || trend.BaselineDelta is not { } delta)
            return new(PostureAlertPreview.Outcome.Unknown, "unverified-trend-evidence-binding");

        // The ledger observes intended exposure, not confirmed criticality or realized connectivity.
        var signal = new PostureAlertPreview.Observation(assessment.Scope,
            Subject(assessment.SubscriptionId, baseline), policy.Revision, projection, capture,
            new DateTimeOffset(observed), CoverageComplete: true, AbsoluteExposure: exposure, BaselineDelta: delta,
            ConfirmedCritical: false, WindowDelta: trend.WindowDelta, ChangePerDay: trend.ChangePerDay,
            ObservedAboveBaselineSpan: trend.ObservedAboveBaselineSpan);
        return PostureAlertPreview.Evaluate(assessment.Scope, policy, signal, previous, nowUtc);
    }

    internal static string Subject(Guid subscriptionId, Guid baselineDesignation) =>
        $"securenow:intended-exposure:{subscriptionId:N}:{baselineDesignation:N}";

    internal static string FindingSubject(string findingId) => $"securenow:finding:{findingId}";

    /// <summary>Maps one comparable capture to shadow preview materiality for a single finding exposure.</summary>
    internal static PostureAlertPreview.Decision EvaluateFinding(SecureNowPostureTrend.ScopedResult assessment,
        PostureLedger.Observation baselineObservation, PostureLedger.Observation latestObservation, string findingId,
        Guid assetId, string scenarioId, PostureAlertPreview.Policy policy, PostureAlertPreview.Episode? previous,
        DateTimeOffset nowUtc)
    {
        var trend = assessment.Trend;
        if (trend.State != SecureNowPostureTrend.Status.Known)
            return new(PostureAlertPreview.Outcome.Unknown, trend.Reason);

        if (string.IsNullOrWhiteSpace(findingId) || findingId != findingId.Trim() || findingId.Length > 240 ||
            assetId == Guid.Empty || string.IsNullOrWhiteSpace(scenarioId) || scenarioId != scenarioId.Trim())
            return new(PostureAlertPreview.Outcome.Unknown, "unverified-finding-exposure-binding");

        if (trend.LatestCapture is not { } capture || capture == Guid.Empty ||
            capture != latestObservation.CaptureId || trend.BaselineDesignation is not { } baseline || baseline == Guid.Empty ||
            assessment.SubscriptionId == Guid.Empty ||
            assessment.ObservedUtc is not { Kind: DateTimeKind.Utc } observed ||
            observed != latestObservation.EffectiveUtc ||
            assessment.ProjectionSha256 is not { } projection || !PostureLedger.IsSha256(projection) ||
            projection != latestObservation.ProjectionSha256 ||
            baselineObservation.SubscriptionId != assessment.SubscriptionId ||
            latestObservation.SubscriptionId != assessment.SubscriptionId)
            return new(PostureAlertPreview.Outcome.Unknown, "unverified-trend-evidence-binding");

        int baselineCount = HasExposure(baselineObservation, assetId, scenarioId) ? 1 : 0;
        int latestCount = HasExposure(latestObservation, assetId, scenarioId) ? 1 : 0;
        var signal = new PostureAlertPreview.Observation(assessment.Scope,
            FindingSubject(findingId), policy.Revision, projection, capture,
            new DateTimeOffset(observed), latestObservation.Complete, latestCount, latestCount - baselineCount,
            ConfirmedCritical: false, WindowDelta: trend.WindowDelta, ChangePerDay: trend.ChangePerDay,
            ObservedAboveBaselineSpan: trend.ObservedAboveBaselineSpan);
        return PostureAlertPreview.Evaluate(assessment.Scope, policy, signal, previous, nowUtc);
    }

    private static bool HasExposure(PostureLedger.Observation observation, Guid assetId, string scenarioId)
    {
        foreach (PostureLedger.Exposure exposure in observation.Exposures)
        {
            string bound = string.IsNullOrWhiteSpace(exposure.ScenarioId)
                ? PostureLedger.IntendedExposureScenarioId
                : exposure.ScenarioId;

            if (exposure.AssetId == assetId && string.Equals(bound, scenarioId, StringComparison.Ordinal))
                return true;
        }

        return false;
    }
}

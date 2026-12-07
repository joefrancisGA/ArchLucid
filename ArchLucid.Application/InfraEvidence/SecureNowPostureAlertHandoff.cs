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
}

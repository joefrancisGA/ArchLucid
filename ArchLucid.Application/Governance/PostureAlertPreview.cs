using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.Governance;

/// <summary>Pure shadow evaluation. No delivery, subscription, episode update or tenant settings write.</summary>
internal static class PostureAlertPreview
{
    internal enum Outcome { Unknown, NoAction, WouldNotify, SuppressDuplicate, WouldRecover }
    internal sealed record Policy(ProjectScopeKey Scope, string Revision, string ComparableModel, int AbsoluteThreshold,
        int BaselineDeltaThreshold, TimeSpan MaximumObservationAge, int? WindowDeltaThreshold = null,
        double? ChangePerDayThreshold = null, TimeSpan? MinObservedAboveBaseline = null);
    internal sealed record Observation(ProjectScopeKey Scope, string SubjectKey, string PolicyRevision,
        string ComparableModel, Guid EvidenceId, DateTimeOffset ObservedUtc, bool CoverageComplete,
        int AbsoluteExposure, int BaselineDelta, bool ConfirmedCritical, int? WindowDelta = null,
        double? ChangePerDay = null, TimeSpan? ObservedAboveBaselineSpan = null);
    internal sealed record Episode(ProjectScopeKey Scope, string SubjectKey, string PolicyRevision,
        Guid LastEvidenceId, DateTimeOffset LastObservedUtc, bool Open, bool CriticalAlreadyNotified);
    internal sealed record Decision(Outcome State, string Reason)
    {
        // This is a preview outcome, not a delivery receipt. The evaluator never sends notifications.
        internal bool WouldSendNotification => State is Outcome.WouldNotify;
    }

    internal static Decision Evaluate(ProjectScopeKey scope, Policy policy, Observation signal, Episode? previous,
        DateTimeOffset nowUtc)
    {
        if (policy.Scope != scope || signal.Scope != scope || !Token(signal.SubjectKey) || !Token(policy.Revision)
            || signal.PolicyRevision != policy.Revision || !Token(policy.ComparableModel)
            || signal.ComparableModel != policy.ComparableModel || signal.EvidenceId == Guid.Empty
            || nowUtc.Offset != TimeSpan.Zero || signal.ObservedUtc.Offset != TimeSpan.Zero
            || signal.ObservedUtc > nowUtc || policy.MaximumObservationAge <= TimeSpan.Zero
            || nowUtc - signal.ObservedUtc >= policy.MaximumObservationAge
            || policy.AbsoluteThreshold < 1 || policy.BaselineDeltaThreshold < 1 || signal.AbsoluteExposure < 0
            || (previous is not null && (previous.Scope != scope || previous.SubjectKey != signal.SubjectKey
                || previous.PolicyRevision != policy.Revision || previous.LastEvidenceId == Guid.Empty
                || previous.LastObservedUtc.Offset != TimeSpan.Zero || previous.LastObservedUtc > signal.ObservedUtc
                || (previous.LastObservedUtc == signal.ObservedUtc && previous.LastEvidenceId != signal.EvidenceId))))
            return new(Outcome.Unknown, "unverified-scope-policy-evidence-or-comparability");

        if (!signal.CoverageComplete && !signal.ConfirmedCritical)
            return new(Outcome.Unknown, "incomplete-coverage-is-not-recovery");

        if (previous?.LastEvidenceId == signal.EvidenceId)
            return new(Outcome.SuppressDuplicate, "same-pinned-observation");

        if (signal.ConfirmedCritical && previous?.CriticalAlreadyNotified != true)
            return new(Outcome.WouldNotify, "confirmed-critical-escalation");

        if (PostureLongitudinalMateriality.MeetsAnyMaterialityThreshold(policy, signal))
            return previous?.Open == true
                ? new(Outcome.SuppressDuplicate, "material-episode-already-open")
                : new(Outcome.WouldNotify, "materiality-threshold-met");

        return previous?.Open == true
            ? PostureLongitudinalMateriality.VerifiedBelowAllThresholds(policy, signal)
                ? new(Outcome.WouldRecover, "verified-below-threshold")
                : new(Outcome.SuppressDuplicate, "longitudinal-signal-incomplete-for-recovery")
            : new(Outcome.NoAction, "below-threshold");
    }

    private static bool Token(string? value) => value is { Length: > 0 and <= 256 }
        && !string.IsNullOrWhiteSpace(value) && value == value.Trim() && !value.Any(char.IsControl);
}

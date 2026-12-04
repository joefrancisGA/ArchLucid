using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.Governance;

/// <summary>Pure shadow evaluation. No delivery, subscription, episode update or tenant settings write.</summary>
internal static class PostureAlertPreview
{
    internal enum Outcome { Unknown, NoAction, WouldNotify, SuppressDuplicate, WouldRecover }
    internal sealed record Policy(ProjectScopeKey Scope, string Revision, string ComparableModel, int AbsoluteThreshold,
        int BaselineDeltaThreshold, TimeSpan MaximumObservationAge);
    internal sealed record Observation(ProjectScopeKey Scope, string SubjectKey, string PolicyRevision,
        string ComparableModel, Guid EvidenceId, DateTimeOffset ObservedUtc, bool CoverageComplete,
        int AbsoluteExposure, int BaselineDelta, bool ConfirmedCritical);
    internal sealed record Episode(ProjectScopeKey Scope, string SubjectKey, string PolicyRevision,
        Guid LastEvidenceId, DateTimeOffset LastObservedUtc, bool Open, bool CriticalAlreadyNotified);
    internal sealed record Decision(Outcome State, string Reason)
    {
        // This is a preview-only evaluator: it never delivers notifications.
        // `SendsNotification` reflects the decision outcome (i.e., whether we *would* notify),
        // not an actual delivery receipt.
        internal bool SendsNotification => State is Outcome.WouldNotify;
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

        if (signal.ConfirmedCritical || signal.AbsoluteExposure >= policy.AbsoluteThreshold
            || signal.BaselineDelta >= policy.BaselineDeltaThreshold)
            return previous?.Open == true
                ? new(Outcome.SuppressDuplicate, "material-episode-already-open")
                : new(Outcome.WouldNotify, "materiality-threshold-met");

        return previous?.Open == true
            ? new(Outcome.WouldRecover, "verified-below-threshold")
            : new(Outcome.NoAction, "below-threshold");
    }

    private static bool Token(string? value) => value is { Length: > 0 and <= 256 }
        && !string.IsNullOrWhiteSpace(value) && value == value.Trim() && !value.Any(char.IsControl);
}

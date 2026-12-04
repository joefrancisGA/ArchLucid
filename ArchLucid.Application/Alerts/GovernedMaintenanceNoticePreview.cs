using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.Alerts;

internal enum MaintenanceCondition { Unknown, VerifiedTransitional, VerifiedPersistent, VerifiedResolved }
internal enum MaintenanceNoticeDisposition { Unchanged, CoalesceUntilRecheck, ReassessNow }
internal sealed record AuthorizedMaintenanceWindow(ProjectScopeKey Project, string ResourceId, string ChangeId,
    string EvidenceId, DateTimeOffset StartsAt, DateTimeOffset EndsAt, bool PolicyAllowsCoalescing);
internal sealed record MaintenanceConditionEvidence(ProjectScopeKey Project, string ResourceId, string ChangeId,
    DateTimeOffset ObservedAt, DateTimeOffset ValidUntil, MaintenanceCondition Condition);
internal sealed record MaintenanceNoticePreview(MaintenanceNoticeDisposition Disposition, DateTimeOffset? RecheckAt);

/// <summary>Preview only. Does not modify alert delivery, findings, collection or adjudication.</summary>
internal static class GovernedMaintenanceNoticePreview
{
    internal static MaintenanceNoticePreview Evaluate(ProjectScopeKey project, string resourceId, FindingSeverity severity,
        bool mandatoryNotice, AuthorizedMaintenanceWindow? window, MaintenanceConditionEvidence? evidence, DateTimeOffset now)
    {
        var unchanged = new MaintenanceNoticePreview(MaintenanceNoticeDisposition.Unchanged, null);
        if (!Enum.IsDefined(severity) || severity >= FindingSeverity.Error || mandatoryNotice
            || window is null || window.Project != project || window.ResourceId != resourceId
            || string.IsNullOrWhiteSpace(resourceId) || string.IsNullOrWhiteSpace(window.ChangeId)
            || string.IsNullOrWhiteSpace(window.EvidenceId) || !window.PolicyAllowsCoalescing
            || window.EndsAt <= window.StartsAt || now < window.StartsAt)
        {
            return unchanged;
        }

        if (evidence is null || evidence.Project != project || evidence.ResourceId != resourceId
            || evidence.ChangeId != window.ChangeId || evidence.ObservedAt < window.StartsAt
            || evidence.ObservedAt >= window.EndsAt || evidence.ObservedAt > now
            || evidence.Condition != MaintenanceCondition.VerifiedTransitional)
        {
            return unchanged;
        }

        var recheck = window.EndsAt <= evidence.ValidUntil ? window.EndsAt : evidence.ValidUntil;
        if (recheck <= evidence.ObservedAt)
            return unchanged;

        return now < recheck
            ? new(MaintenanceNoticeDisposition.CoalesceUntilRecheck, recheck)
            : new(MaintenanceNoticeDisposition.ReassessNow, recheck);
    }
}

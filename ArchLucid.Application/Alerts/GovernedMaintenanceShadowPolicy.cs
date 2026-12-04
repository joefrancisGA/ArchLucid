using ArchLucid.Application.OperationalDependencies;
using ArchLucid.Contracts.Alerts;
using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.Alerts;

/// <summary>Read-only comparison. No value returned here authorizes changing delivery.</summary>
internal static class GovernedMaintenanceShadowPolicy
{
    internal const int MaxApprovals = 32;
    private static readonly TimeSpan MaximumWindow = TimeSpan.FromHours(24);
    private static readonly TimeSpan MaximumEvidenceAge = TimeSpan.FromHours(1);

    internal enum Disposition { OrdinaryPath, WouldCoalesce, Reassess, Escalate, VerifiedRecovery }

    // Inputs cross the service boundary only from an authenticated approval and evidence producer.
    internal sealed record Approval(ProjectScopeKey Scope, string Service, Guid Resource, Guid Change, Guid Revision,
        Guid ApprovalReceipt, Guid Approver, Guid Deployment, string PolicyPin, DateTimeOffset ApprovedUtc,
        DateTimeOffset StartsUtc, DateTimeOffset EndsUtc, bool AllowsCoalescing, bool Revoked);

    internal sealed record DeploymentEvidence(ProjectScopeKey Scope, Guid Resource, Guid Change, Guid Revision, Guid ApprovalReceipt,
        Guid Deployment, Guid EvidenceReceipt, DateTimeOffset ObservedUtc, DateTimeOffset ValidUntilUtc,
        MaintenanceCondition Condition);

    internal sealed record Subject(ProjectScopeKey Scope, Guid AlertId, string Service, Guid Resource, Guid Change,
        Guid Revision, string AlertSeverity, FindingSeverity Severity, bool? MandatoryNotice);

    internal sealed record Decision(Disposition State, string Reason, DateTimeOffset? RecheckUtc = null);

    internal static Decision Evaluate(Subject subject, PinnedOperationalSafetyPolicy policy,
        IReadOnlyList<Approval> approvals, bool approvalsComplete, DeploymentEvidence? observed, DateTimeOffset now)
    {
        // An unmapped severity or unknown mandatory status must take the ordinary path.
        if (ProtectedNotice(subject))
            return Ordinary("severity-or-mandatory-bypass");
        if (!ValidSubject(subject) || !Utc(now) || !approvalsComplete || approvals.Count > MaxApprovals ||
            !PolicyMatches(subject, policy))
            return Ordinary("window-authority-unavailable");

        var relevant = approvals.Where(a => a is not null && a.Scope == subject.Scope && a.Service == subject.Service
            && a.Resource == subject.Resource).ToArray();
        if (relevant.Any(a => !ValidApproval(a)))
            return Ordinary("malformed-approval");

        var matches = relevant.Where(a => !a.Revoked && a.Change == subject.Change && a.Revision == subject.Revision).ToArray();
        if (matches.Length != 1 || !matches[0].AllowsCoalescing ||
            !WithinPolicy(matches[0], policy) || matches[0].PolicyPin != policy.Pin)
            return Ordinary("no-exact-permitted-approval");
        var approval = matches[0];
        if (relevant.Any(a => !a.Revoked && a != approval && Overlaps(a.StartsUtc, a.EndsUtc, approval.StartsUtc, approval.EndsUtc)))
            return Ordinary("overlapping-approvals");
        if (!ValidEvidence(subject, approval, observed, now))
            return Ordinary("unverified-deployment-context");
        var evidence = observed!;
        if (evidence.Condition != MaintenanceCondition.VerifiedTransitional)
            return Ordinary("not-proven-transitional");

        var condition = new MaintenanceConditionEvidence(subject.Scope, subject.Resource.ToString("N"), subject.Change.ToString("N"),
            evidence.ObservedUtc, evidence.ValidUntilUtc, evidence.Condition);
        var window = new AuthorizedMaintenanceWindow(subject.Scope, condition.ResourceId, condition.ChangeId,
            approval.ApprovalReceipt.ToString("N"), approval.StartsUtc, approval.EndsUtc, approval.AllowsCoalescing);
        var preview = GovernedMaintenanceNoticePreview.Evaluate(subject.Scope, condition.ResourceId, subject.Severity,
            false, window, condition, now);
        return preview.Disposition switch
        {
            MaintenanceNoticeDisposition.CoalesceUntilRecheck => new(Disposition.WouldCoalesce, "verified-transitional", preview.RecheckAt),
            MaintenanceNoticeDisposition.ReassessNow => new(Disposition.Reassess, "window-or-evidence-ended", preview.RecheckAt),
            _ => Ordinary("window-not-active"),
        };
    }

    internal static Decision Recheck(Subject subject, Approval? original, DeploymentEvidence? observed,
        DateTimeOffset dueUtc, DateTimeOffset now, bool policyStillPermits)
    {
        if (ProtectedNotice(subject))
            return new(Disposition.Escalate, "severity-or-mandatory-bypass");
        if (!Utc(now) || !Utc(dueUtc) || !ValidSubject(subject))
            return new(Disposition.Escalate, "invalid-recheck-binding");
        if (!policyStillPermits || original is null || original.Revoked || !ValidApproval(original)
            || original.Scope != subject.Scope || original.Service != subject.Service || original.Resource != subject.Resource
            || original.Change != subject.Change || original.Revision != subject.Revision)
            return new(Disposition.Escalate, "approval-cancelled-or-changed");
        if (!ValidEvidence(subject, original, observed, now))
            return now >= dueUtc
                ? new(Disposition.Escalate, "evidence-unresolved-at-recheck")
                : new(Disposition.Reassess, "evidence-unresolved", dueUtc);
        var evidence = observed!;
        if (evidence.Condition == MaintenanceCondition.VerifiedResolved)
            return new(Disposition.VerifiedRecovery, "verified-recovery");
        if (evidence.Condition == MaintenanceCondition.VerifiedPersistent || now >= dueUtc)
            return new(Disposition.Escalate, "persistent-or-window-overrun");
        return new(Disposition.Reassess, "retain-original-deadline", dueUtc);
    }

    internal static bool ValidSubject(Subject s) => s.AlertId != Guid.Empty && s.Resource != Guid.Empty &&
        s.Change != Guid.Empty && s.Revision != Guid.Empty && OperationalSafetyPolicyRules.IsValidServiceId(s.Service);

    internal static bool ProtectedNotice(Subject s) => s.MandatoryNotice is not false ||
        s.AlertSeverity is not (AlertSeverity.Info or AlertSeverity.Warning) ||
        s.Severity is not (FindingSeverity.Info or FindingSeverity.Warning);

    internal static bool Utc(DateTimeOffset value) => value != default && value.Offset == TimeSpan.Zero;

    internal static bool PolicyMatches(Subject s, PinnedOperationalSafetyPolicy p) =>
        p.UnavailableReason is null && p.Effective.CriticalService is not true &&
        (p.ProjectRevision.HasValue || p.ServiceRevision.HasValue) &&
        OperationalSafetyPolicyRules.Matches(p, new OperationalDependencyScope(s.Scope.TenantId, s.Scope.WorkspaceId, s.Scope.ProjectId), s.Service);

    internal static bool WithinPolicy(Approval a, PinnedOperationalSafetyPolicy p) =>
        p.Effective.MaintenanceWindows?.Any(w => w.FromUtc <= a.StartsUtc && w.ToUtc >= a.EndsUtc) == true &&
        p.Effective.ChangeFreezes?.Any(w => Overlaps(w.FromUtc, w.ToUtc, a.StartsUtc, a.EndsUtc)) != true;

    private static bool ValidApproval(Approval a) =>
        a.Change != Guid.Empty && a.Revision != Guid.Empty && a.ApprovalReceipt != Guid.Empty &&
        a.Approver != Guid.Empty && a.Deployment != Guid.Empty && Utc(a.ApprovedUtc) &&
        Utc(a.StartsUtc) && Utc(a.EndsUtc) && a.ApprovedUtc <= a.StartsUtc &&
        a.StartsUtc < a.EndsUtc && a.EndsUtc - a.StartsUtc <= MaximumWindow;

    private static bool ValidEvidence(Subject s, Approval a, DeploymentEvidence? e, DateTimeOffset now) =>
        e is { } row && row.Scope == s.Scope && row.Resource == s.Resource && row.Change == s.Change && row.Revision == s.Revision &&
        row.ApprovalReceipt == a.ApprovalReceipt && row.Deployment == a.Deployment && row.EvidenceReceipt != Guid.Empty &&
        row.Condition is MaintenanceCondition.VerifiedTransitional or MaintenanceCondition.VerifiedPersistent or MaintenanceCondition.VerifiedResolved &&
        Utc(row.ObservedUtc) && Utc(row.ValidUntilUtc) && row.ObservedUtc >= a.StartsUtc && row.ObservedUtc <= now &&
        now < row.ValidUntilUtc && now - row.ObservedUtc < MaximumEvidenceAge;

    private static bool Overlaps(DateTimeOffset a, DateTimeOffset b, DateTimeOffset c, DateTimeOffset d) => a < d && c < b;
    private static Decision Ordinary(string reason) => new(Disposition.OrdinaryPath, reason);
}

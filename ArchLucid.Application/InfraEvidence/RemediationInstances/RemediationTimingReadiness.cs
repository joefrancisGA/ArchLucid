using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.InfraEvidence.RemediationInstances;

/// <summary>Interprets already authorized, scoped evidence. It never grants execution authority.</summary>
internal static class RemediationTimingReadiness
{
    internal sealed record ActionScope(ProjectScopeKey Project, Guid InstanceId, Guid TargetId, Guid PatternVersionId);
    internal sealed record ApprovedWindow(ActionScope Scope, Guid ApprovalId, DateTimeOffset Start, DateTimeOffset End);
    internal sealed record RollbackReceipt(ActionScope Scope, Guid EvidenceId, DateTimeOffset TestedAt, DateTimeOffset ExpiresAt);

    internal enum WindowStatus { Unverified, Outside, Open }
    internal enum RollbackStatus { Unverified, Expired, Current }

    internal sealed record Review(string Recommendation, WindowStatus Window, RollbackStatus Rollback)
    {
        internal bool TimingAndRollbackReady => Window == WindowStatus.Open && Rollback == RollbackStatus.Current;
    }

    internal static Review Evaluate(ActionScope scope, string recommendation, DateTimeOffset at,
        ApprovedWindow? window, RollbackReceipt? rollback)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentException.ThrowIfNullOrWhiteSpace(recommendation);
        if (scope.Project is null || scope.InstanceId == Guid.Empty || scope.TargetId == Guid.Empty
            || scope.PatternVersionId == Guid.Empty)
            throw new ArgumentException(
                "Remediation timing evidence requires a fully specified ActionScope: Project must be non-null, and InstanceId, TargetId, and PatternVersionId must be non-empty GUIDs.",
                nameof(scope));

        WindowStatus windowStatus = WindowStatus.Unverified;
        if (window is not null && window.Scope == scope && window.ApprovalId != Guid.Empty && window.Start < window.End)
            windowStatus = at >= window.Start && at < window.End ? WindowStatus.Open : WindowStatus.Outside;

        RollbackStatus rollbackStatus = RollbackStatus.Unverified;
        if (rollback is not null && rollback.Scope == scope && rollback.EvidenceId != Guid.Empty
            && rollback.TestedAt < rollback.ExpiresAt && rollback.TestedAt <= at)
            rollbackStatus = at < rollback.ExpiresAt ? RollbackStatus.Current : RollbackStatus.Expired;

        return new(recommendation, windowStatus, rollbackStatus);
    }
}

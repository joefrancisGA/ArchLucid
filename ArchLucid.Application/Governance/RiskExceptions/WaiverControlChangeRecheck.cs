using ArchLucid.Contracts.Governance;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.Governance.RiskExceptions;

internal sealed record WaiverControlChange(
    ProjectScopeKey Project, string FindingId, string ControlId, string PriorRevision, string CurrentRevision);

internal enum CurrentControlState { Unknown, ConditionsStillHold, ConditionsFailed }
internal enum WaiverRecheckState { NotApplicable, InsufficientEvidence, ConfirmedConditions, VerifiedConditionFailure }

internal sealed record WaiverConditionEvidence(
    ProjectScopeKey Project, string FindingId, string ControlId, string ControlRevision,
    DateTimeOffset VerifiedAt, DateTimeOffset ValidThrough, CurrentControlState State);

/// <summary>A read-only recheck signal. It neither updates the waiver nor changes finding severity.</summary>
internal static class WaiverControlChangeRecheck
{
    internal static WaiverRecheckState Evaluate(RiskExceptionRecord waiver, string governedControlId,
        WaiverControlChange change, WaiverConditionEvidence? evidence, DateTimeOffset now)
    {
        if (waiver.Status != RiskExceptionStatus.Active || waiver.ExpiresAtUtc <= now
            || waiver.TenantId == Guid.Empty || waiver.WorkspaceId == Guid.Empty || waiver.ProjectId == Guid.Empty
            || change.Project != ProjectScopeKey.Create(waiver.TenantId, waiver.WorkspaceId, waiver.ProjectId)
            || string.IsNullOrWhiteSpace(waiver.FindingId) || waiver.FindingId != change.FindingId
            || string.IsNullOrWhiteSpace(governedControlId) || governedControlId != change.ControlId
            || string.IsNullOrWhiteSpace(change.PriorRevision) || string.IsNullOrWhiteSpace(change.CurrentRevision)
            || change.PriorRevision == change.CurrentRevision)
        {
            return WaiverRecheckState.NotApplicable;
        }

        if (evidence is null || evidence.Project != change.Project || evidence.FindingId != change.FindingId
            || evidence.ControlId != change.ControlId || evidence.ControlRevision != change.CurrentRevision
            || evidence.VerifiedAt < waiver.CreatedAtUtc || evidence.VerifiedAt > now || evidence.ValidThrough <= now)
        {
            return WaiverRecheckState.InsufficientEvidence;
        }

        return evidence.State switch
        {
            CurrentControlState.ConditionsStillHold => WaiverRecheckState.ConfirmedConditions,
            CurrentControlState.ConditionsFailed => WaiverRecheckState.VerifiedConditionFailure,
            _ => WaiverRecheckState.InsufficientEvidence,
        };
    }
}

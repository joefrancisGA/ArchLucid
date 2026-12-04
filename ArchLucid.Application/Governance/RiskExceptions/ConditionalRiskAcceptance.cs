using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Governance;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.Governance;

/// <summary>Checks continuing support for an already authorized waiver without changing the original finding.</summary>
internal static class ConditionalRiskAcceptance
{
    internal enum Outcome { Unverified, Reconsider, ExpiredOrRevoked, Covered }
    internal sealed record Basis(ProjectScopeKey Scope, Guid ExceptionId, string FindingId, string ApproverId,
        DateTimeOffset ApprovedUtc, DateTimeOffset ExpiresUtc, string PolicyRevision, string ControlId, Guid ResourceId,
        string AcceptedEvidenceReference, FindingSeverity OriginalSeverity);
    internal sealed record ControlReceipt(ProjectScopeKey Scope, string ControlId, Guid ResourceId,
        DateTimeOffset ObservedUtc, DateTimeOffset ExpiresUtc, Guid EvidenceId, bool Effective);
    internal sealed record Decision(Outcome State, FindingSeverity OriginalSeverity, string Reason);

    internal static Decision Evaluate(ProjectScopeKey scope, RiskExceptionRecord waiver, Basis? approvedBasis,
        ControlReceipt? control, FindingSeverity originalSeverity, string currentPolicyRevision, DateTimeOffset nowUtc)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(waiver);
        if (!scope.Matches(waiver.TenantId, waiver.WorkspaceId, waiver.ProjectId) || nowUtc.Offset != TimeSpan.Zero
            || waiver.RiskExceptionId == Guid.Empty || !Enum.IsDefined(originalSeverity))
            return new(Outcome.Unverified, originalSeverity, "scope-or-finding-baseline-not-verified");

        if (waiver.Status != RiskExceptionStatus.Active || waiver.RevokedAtUtc is not null || nowUtc >= waiver.ExpiresAtUtc)
            return new(Outcome.ExpiredOrRevoked, originalSeverity, "recorded-waiver-no-longer-effective");

        if (approvedBasis is not { } basis || basis.Scope != scope || basis.ExceptionId != waiver.RiskExceptionId
            || !Token(basis.FindingId) || basis.FindingId != waiver.FindingId || !Token(basis.ControlId) || basis.ResourceId == Guid.Empty
            || !Token(basis.ApproverId) || !Token(waiver.OwnerUserId)
            || string.Equals(basis.ApproverId, waiver.OwnerUserId, StringComparison.OrdinalIgnoreCase)
            || basis.ApprovedUtc.Offset != TimeSpan.Zero || basis.ExpiresUtc.Offset != TimeSpan.Zero
            || waiver.CreatedAtUtc.Offset != TimeSpan.Zero || basis.ApprovedUtc < waiver.CreatedAtUtc
            || basis.ApprovedUtc > nowUtc || basis.ApprovedUtc >= basis.ExpiresUtc
            || basis.ExpiresUtc != waiver.ExpiresAtUtc || !Token(basis.PolicyRevision) || !Token(currentPolicyRevision)
            || !Token(basis.AcceptedEvidenceReference) || basis.AcceptedEvidenceReference != waiver.EvidenceRef)
            return new(Outcome.Unverified, originalSeverity, "approval-or-accepted-evidence-not-bound");

        if (basis.PolicyRevision != currentPolicyRevision || basis.OriginalSeverity != originalSeverity)
            return new(Outcome.Reconsider, originalSeverity, "assessment-or-policy-changed");

        if (control is not { } seen || seen.Scope != scope || seen.ControlId != basis.ControlId
            || seen.ResourceId != basis.ResourceId || seen.EvidenceId == Guid.Empty
            || seen.ObservedUtc.Offset != TimeSpan.Zero || seen.ExpiresUtc.Offset != TimeSpan.Zero
            || seen.ObservedUtc < basis.ApprovedUtc || seen.ObservedUtc > nowUtc || seen.ExpiresUtc <= nowUtc)
            return new(Outcome.Unverified, originalSeverity, "current-matching-control-evidence-required");

        return seen.Effective
            ? new(Outcome.Covered, originalSeverity, "approved-control-remains-effective")
            : new(Outcome.Reconsider, originalSeverity, "compensating-control-no-longer-effective");
    }

    private static bool Token(string? value) => value is { Length: > 0 and <= 256 }
        && !string.IsNullOrWhiteSpace(value) && value == value.Trim() && !value.Any(char.IsControl);
}

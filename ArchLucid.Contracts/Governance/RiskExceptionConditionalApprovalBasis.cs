using ArchLucid.Contracts.Findings;

namespace ArchLucid.Contracts.Governance;

/// <summary>A versioned record of approval facts, not an assertion of current waiver coverage.</summary>
public sealed record RiskExceptionConditionalApprovalBasis(
    int SchemaVersion, int Revision, int? PreviousRevision, Guid RiskExceptionId,
    Guid TenantId, Guid WorkspaceId, Guid ProjectId, string FindingId,
    string OwnerUserId, string ApproverUserId, Guid ApprovalReceiptId,
    DateTimeOffset ApprovedUtc, DateTimeOffset ExpiresUtc,
    string PolicyRevision, string PolicyLimitReference, string BusinessJustification,
    FindingSeverity OriginalSeverity, string OriginalExposure, string AssetCriticality,
    string AcceptedEvidenceReference, string AcceptedEvidenceSha256,
    string CompensatingControlId, Guid ResourceId);

using ArchLucid.Contracts.Findings;

namespace ArchLucid.Contracts.Governance;

/// <summary>Approval facts for a new conditional-approval history revision. Does not change waiver coverage by itself.</summary>
public sealed class RecordRiskExceptionConditionalApprovalRequest
{
    public string OwnerUserId { get; init; } = string.Empty;

    public string ApproverUserId { get; init; } = string.Empty;

    public Guid ApprovalReceiptId { get; init; }

    public DateTimeOffset ApprovedUtc { get; init; }

    public DateTimeOffset ExpiresUtc { get; init; }

    public string PolicyRevision { get; init; } = string.Empty;

    public string PolicyLimitReference { get; init; } = string.Empty;

    public string BusinessJustification { get; init; } = string.Empty;

    public FindingSeverity OriginalSeverity { get; init; }

    public string OriginalExposure { get; init; } = string.Empty;

    public string AssetCriticality { get; init; } = string.Empty;

    public string AcceptedEvidenceReference { get; init; } = string.Empty;

    public string AcceptedEvidenceSha256 { get; init; } = string.Empty;

    public string CompensatingControlId { get; init; } = string.Empty;

    public Guid ResourceId { get; init; }
}
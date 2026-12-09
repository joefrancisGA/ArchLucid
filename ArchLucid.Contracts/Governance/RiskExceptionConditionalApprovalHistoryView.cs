namespace ArchLucid.Contracts.Governance;

/// <summary>Read-only conditional-approval history for a scoped risk exception. Does not assert current coverage.</summary>
public enum RiskExceptionConditionalApprovalHistoryStatus
{
    NotFound = 0,
    LegacyWithoutConditionalBasis = 1,
    Unverified = 2,
    Recorded = 3,
}

public sealed record RiskExceptionConditionalApprovalHistoryView(
    RiskExceptionConditionalApprovalHistoryStatus Status,
    RiskExceptionConditionalApprovalBasis? RecordedBasis);
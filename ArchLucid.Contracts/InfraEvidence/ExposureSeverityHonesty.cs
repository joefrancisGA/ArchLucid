using ArchLucid.Contracts.Findings;

namespace ArchLucid.Contracts.InfraEvidence;

/// <summary>
/// FND-160: separates verified severity from evidence-supported plausible bounds and investigation limits.
/// Does not authorize suppression of unresolved critical exposure.
/// </summary>
public sealed record ExposureSeverityHonesty(
    FindingSeverity? VerifiedSeverity,
    FindingSeverity MaximumPlausibleSeverity,
    ExposureConfidenceBand ConfidenceBand,
    bool CoverageComplete,
    bool BudgetOrSearchLimited,
    bool RequiresAuthorizedHumanEscalation,
    string? DeferredWorkSummary);

public enum ExposureConfidenceBand
{
    Verified,
    BoundedPlausible,
    Inconclusive,
}
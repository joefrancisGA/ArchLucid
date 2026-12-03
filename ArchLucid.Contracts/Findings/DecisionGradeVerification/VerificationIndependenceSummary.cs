namespace ArchLucid.Contracts.Findings.DecisionGradeVerification;

/// <summary>
///     Package-level verification counts. Model-only checks are never included in the verified count.
/// </summary>
public sealed record VerificationIndependenceSummary(
    int TotalDecisionGradeFindings,
    int IndependentlyVerifiedCount,
    int ModelOnlyCount,
    int UnverifiedCount,
    string EvidenceBasis,
    bool VerificationPassExists);

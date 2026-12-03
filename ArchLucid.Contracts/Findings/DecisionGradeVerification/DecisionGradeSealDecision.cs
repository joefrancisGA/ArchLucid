namespace ArchLucid.Contracts.Findings.DecisionGradeVerification;

/// <summary>
///     Whether a finding may enter the stable-conclusion lane. Unresolved high-severity gaps stay out.
/// </summary>
public sealed record DecisionGradeSealDecision(string FindingId, bool Sealed, string Reason);

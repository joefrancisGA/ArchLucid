namespace ArchLucid.Contracts.Findings.DecisionGradeVerification;

/// <summary>
///     What a finding actually examined. A missing scope must not be read as full-system coverage.
/// </summary>
public sealed record FindingEvidenceScopeStatement(
    string FindingId,
    string Examined,
    string Omitted,
    string Limitation)
{
    public const string ScopeUnavailable =
        "Scope unavailable. This finding does not establish system-wide coverage.";

    public bool UsesUnavailableScope =>
        string.Equals(Examined, ScopeUnavailable, StringComparison.Ordinal)
        || string.Equals(Limitation, ScopeUnavailable, StringComparison.Ordinal);
}

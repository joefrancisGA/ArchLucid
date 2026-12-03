using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Findings.DecisionGradeVerification;

namespace ArchLucid.Application.Findings.DecisionGradeVerification;

/// <summary>
///     States the evidence a finding examined. High severity with no refs cannot claim coverage.
/// </summary>
public static class FindingEvidenceScopeResolver
{
    public static FindingEvidenceScopeStatement Resolve(Finding finding)
    {
        ArgumentNullException.ThrowIfNull(finding);

        if (IsHighSeverity(finding) && !HasEvidenceRefs(finding))
        {
            return Unavailable(finding.FindingId);
        }

        string examined = FirstText(finding, FindingPropertyKeys.EvidenceExamined)
            ?? DescribeRefs(finding.EvidenceRefs);
        string omitted = FirstText(finding, FindingPropertyKeys.EvidenceOmitted)
            ?? "Items not listed in the evidence refs were not examined.";
        string limitation = FirstText(finding, FindingPropertyKeys.EvidenceLimitation)
            ?? "This scope is limited to the cited evidence.";

        return new FindingEvidenceScopeStatement(finding.FindingId, examined, omitted, limitation);
    }

    public static bool IsHighSeverity(Finding finding) =>
        finding.Severity is FindingSeverity.Error or FindingSeverity.Critical;

    private static FindingEvidenceScopeStatement Unavailable(string findingId) =>
        new(
            findingId,
            FindingEvidenceScopeStatement.ScopeUnavailable,
            "Coverage outside the cited evidence was not established.",
            FindingEvidenceScopeStatement.ScopeUnavailable);

    private static bool HasEvidenceRefs(Finding finding) =>
        finding.EvidenceRefs.Any(reference => !string.IsNullOrWhiteSpace(reference));

    private static string DescribeRefs(IReadOnlyList<string> evidenceRefs)
    {
        List<string> refs = evidenceRefs
            .Where(reference => !string.IsNullOrWhiteSpace(reference))
            .Select(reference => reference.Trim())
            .ToList();

        if (refs.Count == 0)
        {
            return "No evidence refs were stored.";
        }

        return string.Join(", ", refs);
    }

    private static string? FirstText(Finding finding, string key)
    {
        if (!finding.Properties.TryGetValue(key, out string? value) || string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return value.Trim();
    }
}

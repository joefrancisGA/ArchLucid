using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.Analysis.HistoricalRevalidation;

internal enum HistoricalFindingChange
{
    Inconclusive,
    Unchanged,
    WordingOnly,
    DecisionChanged,
    RecommendationEvidenceLost,
}

/// <summary>
/// Conservative, read-only comparison of two resolved observations of the same finding.
/// DecisionBasisKey is a governed caller-supplied canonical key for the decision inputs not
/// modeled by Finding (confidence, residual risk, decision or evidence interpretation).
/// An incomplete capture cannot establish equivalence, even when its retained text matches.
/// </summary>
internal static class HistoricalFindingMateriality
{
    internal static HistoricalFindingChange Compare(
        ProjectScopeKey originalScope,
        Finding original,
        string? originalDecisionBasisKey,
        ProjectScopeKey correctedScope,
        Finding corrected,
        string? correctedDecisionBasisKey,
        bool hasComparableEvidenceCoverage)
    {
        if (originalScope != correctedScope || string.IsNullOrWhiteSpace(original.FindingId)
            || !string.Equals(original.FindingId, corrected.FindingId, StringComparison.Ordinal)
            || string.IsNullOrWhiteSpace(originalDecisionBasisKey)
            || string.IsNullOrWhiteSpace(correctedDecisionBasisKey)
            || !hasComparableEvidenceCoverage)
            return HistoricalFindingChange.Inconclusive;

        var originalEvidence = References(original.EvidenceRefs);
        var correctedEvidence = References(corrected.EvidenceRefs);
        if (original.RecommendedActions.Count > 0)
        {
            if (originalEvidence.Count == 0)
                return HistoricalFindingChange.Inconclusive;
            if (!originalEvidence.IsSubsetOf(correctedEvidence))
                return HistoricalFindingChange.RecommendationEvidenceLost;
        }

        if (original.Severity != corrected.Severity || original.FindingType != corrected.FindingType
            || !string.Equals(originalDecisionBasisKey, correctedDecisionBasisKey, StringComparison.Ordinal)
            || !original.RecommendedActions.SequenceEqual(corrected.RecommendedActions, StringComparer.Ordinal)
            || !originalEvidence.SetEquals(correctedEvidence))
            return HistoricalFindingChange.DecisionChanged;

        return original.Title == corrected.Title && original.Rationale == corrected.Rationale
            ? HistoricalFindingChange.Unchanged
            : HistoricalFindingChange.WordingOnly;
    }

    private static HashSet<string> References(IEnumerable<string> values) =>
        values.Where(value => !string.IsNullOrWhiteSpace(value)).ToHashSet(StringComparer.Ordinal);
}

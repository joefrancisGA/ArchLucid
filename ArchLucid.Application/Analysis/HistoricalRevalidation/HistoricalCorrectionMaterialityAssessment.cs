using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Analysis.HistoricalRevalidation;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.Analysis.HistoricalRevalidation;

/// <summary>
/// Offline campaign assessment: comparison rows, conservative rollup, adjudication gate, and notice triage.
/// Does not authorize delivery or supersession.
/// </summary>
internal static class HistoricalCorrectionMaterialityAssessment
{
    internal sealed record Result(
        HistoricalCorrectionMateriality Materiality,
        bool HumanAdjudicationPending,
        IReadOnlyList<HistoricalFindingMaterialityAdjudicationGate.PendingFinding> PendingFindings,
        string NoticePreviewRecommendation,
        string CriteriaVersion);

    internal static Result Assess(
        ProjectScopeKey scope,
        IReadOnlyList<HistoricalFindingComparisonReport.Observation> original,
        IReadOnlyList<HistoricalFindingComparisonReport.Observation> corrected,
        bool hasComparableEvidenceCoverage,
        HistoricalCorrectionNoticeObligation obligation,
        bool scopeVerified,
        IHistoricalFindingMaterialityCriteria? criteria = null)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(original);
        ArgumentNullException.ThrowIfNull(corrected);

        IHistoricalFindingMaterialityCriteria resolved = criteria ?? new DefaultHistoricalFindingMaterialityCriteria();
        IReadOnlyList<HistoricalFindingComparisonReport.Row> rows = HistoricalFindingComparisonReport.Build(
            scope, original, scope, corrected, hasComparableEvidenceCoverage);
        Dictionary<string, (Finding Original, Finding Corrected)> pairs = Pair(original, corrected);
        HistoricalFindingMaterialityAdjudicationGate.Result gate = HistoricalFindingMaterialityAdjudicationGate.Evaluate(
            scope, rows, pairs, resolved);
        HistoricalCorrectionMateriality materiality = HistoricalFindingMaterialityRollup.Rollup(rows);
        string notice = HistoricalCorrectionNoticePreview.Preview(
            materiality, obligation, scopeVerified, gate.RequiresHumanAdjudication);

        return new(materiality, gate.RequiresHumanAdjudication, gate.Pending, notice, resolved.CriteriaVersion);
    }

    private static Dictionary<string, (Finding Original, Finding Corrected)> Pair(
        IReadOnlyList<HistoricalFindingComparisonReport.Observation> original,
        IReadOnlyList<HistoricalFindingComparisonReport.Observation> corrected)
    {
        Dictionary<string, Finding> before = Index(original);
        Dictionary<string, Finding> after = Index(corrected);
        Dictionary<string, (Finding Original, Finding Corrected)> pairs =
            new(StringComparer.Ordinal);

        foreach (string findingId in before.Keys.Intersect(after.Keys, StringComparer.Ordinal))
            pairs[findingId] = (before[findingId], after[findingId]);

        return pairs;
    }

    private static Dictionary<string, Finding> Index(IReadOnlyList<HistoricalFindingComparisonReport.Observation> observations)
    {
        Dictionary<string, Finding> indexed = new(StringComparer.Ordinal);

        foreach (HistoricalFindingComparisonReport.Observation observation in observations)
        {
            if (observation?.Finding?.FindingId is not { Length: > 0 } findingId)
                continue;

            indexed.TryAdd(findingId, observation.Finding);
        }

        return indexed;
    }
}
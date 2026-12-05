using ArchLucid.Core.Analysis.HistoricalRevalidation;

namespace ArchLucid.Application.Analysis.HistoricalRevalidation;

/// <summary>Rolls per-finding comparison rows into one conservative campaign materiality classification.</summary>
internal static class HistoricalFindingMaterialityRollup
{
    internal static HistoricalCorrectionMateriality ClassifyFindingChange(HistoricalFindingChange change) =>
        change switch
        {
            HistoricalFindingChange.DecisionChanged => HistoricalCorrectionMateriality.VerifiedMaterial,
            HistoricalFindingChange.RecommendationEvidenceLost => HistoricalCorrectionMateriality.VerifiedMaterial,
            HistoricalFindingChange.Unchanged => HistoricalCorrectionMateriality.VerifiedNoChange,
            HistoricalFindingChange.WordingOnly => HistoricalCorrectionMateriality.VerifiedNoChange,
            HistoricalFindingChange.Inconclusive => HistoricalCorrectionMateriality.Inconclusive,
            _ => throw new ArgumentOutOfRangeException(nameof(change), change, "Unsupported finding change classification."),
        };

    internal static HistoricalCorrectionMateriality Rollup(
        IReadOnlyList<HistoricalFindingComparisonReport.Row> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);

        if (rows.Count == 0)
            return HistoricalCorrectionMateriality.Inconclusive;

        HistoricalCorrectionMateriality rolled = HistoricalCorrectionMateriality.VerifiedNoChange;
        foreach (HistoricalFindingComparisonReport.Row row in rows)
        {
            HistoricalCorrectionMateriality next = ClassifyFindingChange(row.Change);

            if (next == HistoricalCorrectionMateriality.VerifiedMaterial)
                return HistoricalCorrectionMateriality.VerifiedMaterial;

            if (next == HistoricalCorrectionMateriality.Inconclusive)
                rolled = HistoricalCorrectionMateriality.Inconclusive;
        }

        return rolled;
    }
}
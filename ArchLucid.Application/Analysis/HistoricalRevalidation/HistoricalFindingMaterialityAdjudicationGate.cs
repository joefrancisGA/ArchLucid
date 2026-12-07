using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.Analysis.HistoricalRevalidation;

/// <summary>Offline gate that records which finding comparisons still need human adjudication.</summary>
internal static class HistoricalFindingMaterialityAdjudicationGate
{
    internal sealed record PendingFinding(string FindingId, HistoricalFindingChange Change, string CriteriaVersion);

    internal sealed record Result(bool RequiresHumanAdjudication, IReadOnlyList<PendingFinding> Pending);

    internal static Result Evaluate(
        ProjectScopeKey scope,
        IReadOnlyList<HistoricalFindingComparisonReport.Row> rows,
        IReadOnlyDictionary<string, (Finding Original, Finding Corrected)> pairedObservations,
        IHistoricalFindingMaterialityCriteria criteria)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(pairedObservations);
        ArgumentNullException.ThrowIfNull(criteria);

        List<PendingFinding> pending = [];

        foreach (HistoricalFindingComparisonReport.Row row in rows)
        {
            Finding? original = null;
            Finding? corrected = null;

            if (pairedObservations.TryGetValue(row.FindingId, out (Finding Original, Finding Corrected) pair))
            {
                original = pair.Original;
                corrected = pair.Corrected;
            }

            if (!criteria.RequiresHumanAdjudication(scope, row.Change, original, corrected))
                continue;

            pending.Add(new(row.FindingId, row.Change, criteria.CriteriaVersion));
        }

        return new(pending.Count > 0, pending.AsReadOnly());
    }
}
using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.Analysis.HistoricalRevalidation;

/// <summary>Offline comparison of independently resolved observations. Does not publish or authorize a correction.</summary>
internal static class HistoricalFindingComparisonReport
{
    internal sealed record Observation(Finding Finding, string? DecisionBasisKey);

    internal sealed record Row(string FindingId, HistoricalFindingChange Change);

    internal static IReadOnlyList<Row> Build(
        ProjectScopeKey originalScope,
        IReadOnlyList<Observation> original,
        ProjectScopeKey correctedScope,
        IReadOnlyList<Observation> corrected,
        bool hasComparableEvidenceCoverage)
    {
        ArgumentNullException.ThrowIfNull(originalScope);
        ArgumentNullException.ThrowIfNull(correctedScope);
        if (originalScope != correctedScope)
            throw new ArgumentException("A comparison requires observations from the same project scope.", nameof(correctedScope));

        var before = Index(original);
        var after = Index(corrected);
        return before.Keys.Union(after.Keys, StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)
            .Select(id => new Row(id,
                before.TryGetValue(id, out var prior) && after.TryGetValue(id, out var next)
                    ? HistoricalFindingMateriality.Compare(originalScope, prior.Finding, prior.DecisionBasisKey,
                        correctedScope, next.Finding, next.DecisionBasisKey, hasComparableEvidenceCoverage)
                    // One-sided evidence alone cannot establish addition or withdrawal.
                    : HistoricalFindingChange.Inconclusive))
            .ToArray();
    }

    private static Dictionary<string, Observation> Index(IReadOnlyList<Observation> observations)
    {
        ArgumentNullException.ThrowIfNull(observations);
        Dictionary<string, Observation> result = new(StringComparer.Ordinal);
        foreach (var observation in observations)
        {
            if (observation?.Finding?.FindingId is not { } id || string.IsNullOrWhiteSpace(id)
                || !result.TryAdd(id, observation))
                throw new ArgumentException("Every observation must have a unique finding identity.", nameof(observations));
        }

        return result;
    }
}

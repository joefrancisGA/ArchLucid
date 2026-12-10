using ArchLucid.Application.InfraEvidence.RemediationPortfolio;
using ArchLucid.Contracts.Architecture;

namespace ArchLucid.Application.Architecture;

/// <summary>FND-149: resource/guardrail ready options when second-order gates block recommendation.</summary>
internal static class SystemicRootCausePortfolioLowerConcentrationAlternatives
{
    internal const int MaxAlternatives = 4;

    internal static bool ShouldSurface(IReadOnlyList<string> secondOrderAdvisoryGaps) =>
        SystemicRootCausePortfolioSecondOrderGapPolicy.BlocksRecommendation(secondOrderAdvisoryGaps);

    internal static List<string> SelectReadyOptionIds(
        IReadOnlyList<PortfolioOptionAssessment> options,
        IReadOnlyList<string> secondOrderAdvisoryGaps,
        IReadOnlyList<SystemicRootCausePortfolioConcentrationContingencyDelta> concentrationDeltas)
    {
        if (!ShouldSurface(secondOrderAdvisoryGaps))
        {
            return [];
        }

        HashSet<string> hotspotDependencies = BuildHotspotDependencies(concentrationDeltas);

        IEnumerable<PortfolioOptionAssessment> candidates = options
            .Where(static row => row.Status == PortfolioOptionStatus.ReadyWithinModeledBounds)
            .Where(static row => row.Layer is RemediationCausalLayer.Resource or RemediationCausalLayer.Guardrail);

        if (hotspotDependencies.Count > 0)
        {
            return candidates
                .OrderBy(row => ContingencySpreadScore(row, hotspotDependencies))
                .ThenByDescending(static row => row.Plan?.ModeledCoveragePoints ?? 0)
                .ThenBy(static row => row.OptionId, StringComparer.Ordinal)
                .Select(static row => row.OptionId)
                .Take(MaxAlternatives)
                .ToList();
        }

        return candidates
            .OrderByDescending(static row => row.Plan?.ModeledCoveragePoints ?? 0)
            .ThenBy(static row => row.OptionId, StringComparer.Ordinal)
            .Select(static row => row.OptionId)
            .Take(MaxAlternatives)
            .ToList();
    }

    private static HashSet<string> BuildHotspotDependencies(
        IReadOnlyList<SystemicRootCausePortfolioConcentrationContingencyDelta> concentrationDeltas)
    {
        HashSet<string> hotspots = new(StringComparer.Ordinal);

        foreach (SystemicRootCausePortfolioConcentrationContingencyDelta delta in concentrationDeltas)
        {
            foreach (string dependencyId in delta.UnavailableDependencyIds)
            {
                if (!string.IsNullOrWhiteSpace(dependencyId))
                {
                    hotspots.Add(dependencyId.Trim());
                }
            }
        }

        return hotspots;
    }

    private static int ContingencySpreadScore(
        PortfolioOptionAssessment row,
        HashSet<string> hotspotDependencies)
    {
        if (hotspotDependencies.Count == 0 || row.Plan?.SelectedActionIds is not { Count: > 0 } actions)
        {
            return 0;
        }

        return actions.Count(hotspotDependencies.Contains);
    }
}
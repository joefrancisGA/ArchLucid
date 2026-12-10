using ArchLucid.Application.InfraEvidence.RemediationPortfolio;

namespace ArchLucid.Application.Architecture;

/// <summary>FND-149: resource/guardrail ready options when shared-module concentration blocks recommendation.</summary>
internal static class SystemicRootCausePortfolioLowerConcentrationAlternatives
{
    internal const int MaxAlternatives = 4;

    internal static bool ShouldSurface(IReadOnlyList<string> secondOrderAdvisoryGaps) =>
        SystemicRootCausePortfolioSecondOrderGapPolicy.BlocksRecommendation(secondOrderAdvisoryGaps);

    internal static List<string> SelectReadyOptionIds(
        IReadOnlyList<PortfolioOptionAssessment> options,
        IReadOnlyList<string> secondOrderAdvisoryGaps)
    {
        if (!ShouldSurface(secondOrderAdvisoryGaps))
        {
            return [];
        }

        return options
            .Where(static row => row.Status == PortfolioOptionStatus.ReadyWithinModeledBounds)
            .Where(static row => row.Layer is RemediationCausalLayer.Resource or RemediationCausalLayer.Guardrail)
            .OrderByDescending(static row => row.Plan?.ModeledCoveragePoints ?? 0)
            .ThenBy(static row => row.OptionId, StringComparer.Ordinal)
            .Select(static row => row.OptionId)
            .Take(MaxAlternatives)
            .ToList();
    }
}
using ArchLucid.Contracts.Agents;

namespace ArchLucid.Application.Agents;

/// <summary>
///     Maps <see cref="IPromptVariantStatsService" /> aggregates to human-review weight hints (TB-687); never auto-promotes.
/// </summary>
public sealed class PromptVariantAbHarness(IPromptVariantStatsService statsService)
{
    private const double ReviewFloorMeanSemanticScore = 0.72;

    private readonly IPromptVariantStatsService _statsService =
        statsService ?? throw new ArgumentNullException(nameof(statsService));

    public async Task<IReadOnlyList<PromptVariantAbHarnessRecommendation>> RecommendAsync(
        string promptTemplateName,
        CancellationToken cancellationToken = default)
    {
        PromptVariantStatsResponse stats =
            await _statsService.GetStatsAsync(promptTemplateName, cancellationToken);

        List<PromptVariantAbHarnessRecommendation> recommendations = [];

        foreach (PromptVariantStatsItem variant in stats.Variants)
        {
            if (variant is null || string.IsNullOrWhiteSpace(variant.VariantKey))
            {
                continue;
            }

            string recommendation = BuildRecommendation(variant);

            recommendations.Add(new PromptVariantAbHarnessRecommendation
            {
                PromptTemplateName = stats.PromptTemplateName,
                VariantKey = variant.VariantKey,
                MeanSemanticScore = variant.MeanSemanticScore,
                Recommendation = recommendation,
            });
        }

        return recommendations.OrderBy(r => r.VariantKey, StringComparer.Ordinal).ToList();
    }

    private static string BuildRecommendation(PromptVariantStatsItem variant)
    {
        if (variant.SampleCount < 5)
        {
            return "Insufficient TB-683 samples; keep weight unchanged pending owner review.";
        }

        if (variant.MeanSemanticScore >= ReviewFloorMeanSemanticScore && variant.QualityGatePassRate >= 0.9)
        {
            return "Candidate for weight increase — requires documented owner approval before production.";
        }

        if (variant.MeanSemanticScore < ReviewFloorMeanSemanticScore)
        {
            return "Flag for human review; do not auto-promote or increase weight.";
        }

        return "Neutral; continue measuring via TB-683 nightly artifacts.";
    }
}
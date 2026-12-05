using ArchLucid.Contracts.Advisory.Learning;

namespace ArchLucid.Persistence.Advisory;

internal static class RecommendationScopeHistoryLimits
{
    internal static int ClampTake(int take) =>
        Math.Clamp(take <= 0 ? 50 : take, 1, RecommendationLearningAlgorithmVersions.RebuildBatchCap);
}

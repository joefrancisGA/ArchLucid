using ArchLucid.Contracts.Architecture;

namespace ArchLucid.Application.Architecture;

/// <summary>Resource scope helpers for FND-147 portfolio recommended vs peer action bindings.</summary>
internal static class SecondOrderRiskPortfolioRecommendedActionResourceScope
{
    internal static HashSet<string> BuildScopedResources(
        SystemicRootCausePortfolioProposalBinding binding,
        string recommendedOptionId)
    {
        HashSet<string> scoped = new(StringComparer.Ordinal);

        foreach (SystemicRootCausePortfolioActionDraft action in binding.Actions)
        {
            if (!string.Equals(action.LinkedLayerOptionId, recommendedOptionId, StringComparison.Ordinal))
            {
                continue;
            }

            AddResource(scoped, action.TargetCloudResourceId);
        }

        return scoped;
    }

    internal static HashSet<string> BuildDroppedResources(
        SystemicRootCausePortfolioProposalBinding binding,
        string recommendedOptionId,
        HashSet<string> scopedResources)
    {
        HashSet<string> nonRecommended = new(StringComparer.Ordinal);

        foreach (SystemicRootCausePortfolioActionDraft action in binding.Actions)
        {
            if (string.Equals(action.LinkedLayerOptionId, recommendedOptionId, StringComparison.Ordinal))
            {
                continue;
            }

            AddResource(nonRecommended, action.TargetCloudResourceId);
        }

        nonRecommended.ExceptWith(scopedResources);

        return nonRecommended;
    }

    internal static void AddResource(HashSet<string> targets, string? targetCloudResourceId)
    {
        if (string.IsNullOrWhiteSpace(targetCloudResourceId))
        {
            return;
        }

        if (!Guid.TryParse(targetCloudResourceId, out Guid parsed) || parsed == Guid.Empty)
        {
            return;
        }

        targets.Add(parsed.ToString("D").ToLowerInvariant());
    }
}
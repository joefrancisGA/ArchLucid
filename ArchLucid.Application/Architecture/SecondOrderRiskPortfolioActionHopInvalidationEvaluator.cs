using ArchLucid.Contracts.Architecture;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.Architecture;

/// <summary>FND-147 slice 6: hop-level invalidation when recommended portfolio actions narrow resource scope.</summary>
internal static class SecondOrderRiskPortfolioActionHopInvalidationEvaluator
{
    internal const int MaxHopTokens = 8;

    internal sealed record Result(IReadOnlyList<string> AdvisoryGaps, IReadOnlyList<string> EvidenceGaps);

    internal static Result Evaluate(
        SystemicRootCauseRemediationAdvisoryResponse? advisory,
        IReadOnlyList<SystemicRootCauseCandidate> candidates,
        IReadOnlyList<SecurityEvidencePathWithHops>? attackPathsWithHops)
    {
        if (advisory?.PortfolioProposalBinding is not { } binding
            || string.IsNullOrWhiteSpace(advisory.RecommendedOptionId))
        {
            return new Result([], []);
        }

        string recommendedOptionId = advisory.RecommendedOptionId.Trim();
        HashSet<string> scopedResources = BuildScopedResources(binding, recommendedOptionId);

        if (scopedResources.Count == 0)
        {
            return new Result([], ["portfolio_recommended_action_resources_unmapped"]);
        }

        if (attackPathsWithHops is null || attackPathsWithHops.Count == 0)
        {
            return new Result([], []);
        }

        HashSet<string> invalidatedPaths = BuildInvalidatedPaths(candidates, recommendedOptionId);

        if (invalidatedPaths.Count == 0)
        {
            return new Result([], []);
        }

        HashSet<string> droppedResources = BuildDroppedResources(binding, recommendedOptionId, scopedResources);

        if (droppedResources.Count == 0)
        {
            return new Result([], []);
        }

        List<string> gaps = [];

        foreach (SecurityEvidencePathWithHops row in attackPathsWithHops)
        {
            string pathKey = row.Path.PathId.ToString("D");

            if (!invalidatedPaths.Contains(pathKey))
            {
                continue;
            }

            foreach (SecurityEvidencePathHopRecord hop in row.Hops)
            {
                if (hop.CloudResourceId is not Guid cloudResourceId || cloudResourceId == Guid.Empty)
                {
                    continue;
                }

                string resourceKey = cloudResourceId.ToString("D").ToLowerInvariant();

                if (!droppedResources.Contains(resourceKey))
                {
                    continue;
                }

                gaps.Add($"attack_path_hop_invalidation:{resourceKey}:{pathKey}");

                if (gaps.Count >= MaxHopTokens)
                {
                    return new Result(Order(gaps), []);
                }
            }
        }

        return new Result(Order(gaps), []);
    }

    private static HashSet<string> BuildScopedResources(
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

    private static HashSet<string> BuildDroppedResources(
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

    private static HashSet<string> BuildInvalidatedPaths(
        IReadOnlyList<SystemicRootCauseCandidate> candidates,
        string recommendedOptionId)
    {
        string? focusedCandidateId = SecondOrderRiskRecommendedOptionBinding.TryExtractCandidateId(recommendedOptionId);

        if (focusedCandidateId is null)
        {
            return [];
        }

        HashSet<string> baseline = new(StringComparer.OrdinalIgnoreCase);
        HashSet<string> proposed = new(StringComparer.OrdinalIgnoreCase);

        foreach (SystemicRootCauseCandidate candidate in candidates)
        {
            foreach (string pathId in NormalizePaths(candidate.CorrelatedAttackPathIds))
            {
                baseline.Add(pathId);
            }

            if (!string.Equals(candidate.CandidateId, focusedCandidateId, StringComparison.Ordinal))
            {
                continue;
            }

            foreach (string pathId in NormalizePaths(candidate.CorrelatedAttackPathIds))
            {
                proposed.Add(pathId);
            }
        }

        return baseline.Except(proposed, StringComparer.OrdinalIgnoreCase).ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    private static void AddResource(HashSet<string> targets, string? targetCloudResourceId)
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

    private static IEnumerable<string> NormalizePaths(IReadOnlyList<string> pathIds) =>
        pathIds
            .Where(static id => !string.IsNullOrWhiteSpace(id))
            .Select(static id => Guid.TryParse(id, out Guid parsed) ? parsed.ToString("D") : id.Trim());

    private static List<string> Order(List<string> gaps) =>
        gaps.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList();
}
using ArchLucid.Application.OperationalDependencies;
using ArchLucid.Contracts.Architecture;

namespace ArchLucid.Application.Architecture;

/// <summary>FND-147 slice 7: operational dependency edges coupling dropped peer resources to recommended scope.</summary>
internal static class SecondOrderRiskPortfolioDependencyEdgeInvalidationEvaluator
{
    internal const int MaxEdgeTokens = 8;

    internal sealed record Result(IReadOnlyList<string> AdvisoryGaps, IReadOnlyList<string> EvidenceGaps);

    internal static Result Evaluate(
        SystemicRootCauseRemediationAdvisoryResponse? advisory,
        OperationalDependencyGraph? graph)
    {
        if (advisory?.PortfolioProposalBinding is not { } binding
            || string.IsNullOrWhiteSpace(advisory.RecommendedOptionId))
        {
            return new Result([], []);
        }

        if (graph is null || graph.Edges.Count == 0)
        {
            return new Result([], []);
        }

        string recommendedOptionId = advisory.RecommendedOptionId.Trim();
        HashSet<string> scopedResources =
            SecondOrderRiskPortfolioRecommendedActionResourceScope.BuildScopedResources(binding, recommendedOptionId);

        if (scopedResources.Count == 0)
        {
            return new Result([], []);
        }

        HashSet<string> droppedResources =
            SecondOrderRiskPortfolioRecommendedActionResourceScope.BuildDroppedResources(
                binding,
                recommendedOptionId,
                scopedResources);

        if (droppedResources.Count == 0)
        {
            return new Result([], []);
        }

        HashSet<string> scopedCoupledDependencies = BuildScopedCoupledDependencies(graph, scopedResources);
        List<string> advisoryGaps = [];
        HashSet<string> droppedWithoutEdge = new(droppedResources, StringComparer.Ordinal);

        foreach (OperationalDependencyEdge edge in graph.Edges)
        {
            string? dependentResource = TryNormalizeResourceNodeId(edge.DependentId);
            string? dependencyResource = TryNormalizeResourceNodeId(edge.DependencyId);

            if (dependentResource is not null)
            {
                droppedWithoutEdge.Remove(dependentResource);
            }

            if (dependentResource is null || dependencyResource is null)
            {
                continue;
            }

            bool couplesScopedScope =
                scopedResources.Contains(dependencyResource)
                || scopedCoupledDependencies.Contains(dependencyResource);

            if (droppedResources.Contains(dependentResource) && couplesScopedScope)
            {
                advisoryGaps.Add($"portfolio_dependency_edge_invalidation:{dependentResource}:{dependencyResource}");

                if (advisoryGaps.Count >= MaxEdgeTokens)
                {
                    return BuildResult(advisoryGaps, droppedWithoutEdge);
                }
            }

            if (scopedResources.Contains(dependentResource) && droppedResources.Contains(dependencyResource))
            {
                advisoryGaps.Add($"portfolio_dependency_edge_invalidation:{dependentResource}:{dependencyResource}");

                if (advisoryGaps.Count >= MaxEdgeTokens)
                {
                    return BuildResult(advisoryGaps, droppedWithoutEdge);
                }
            }
        }

        return BuildResult(advisoryGaps, droppedWithoutEdge);
    }

    private static Result BuildResult(List<string> advisoryGaps, HashSet<string> droppedWithoutEdge)
    {
        List<string> evidenceGaps = [];

        if (advisoryGaps.Count == 0 && droppedWithoutEdge.Count > 0)
        {
            evidenceGaps.Add("portfolio_dependency_edge_unmapped_for_dropped_resources");
        }

        return new Result(Order(advisoryGaps), Order(evidenceGaps));
    }

    private static HashSet<string> BuildScopedCoupledDependencies(
        OperationalDependencyGraph graph,
        HashSet<string> scopedResources)
    {
        HashSet<string> coupled = new(StringComparer.Ordinal);

        foreach (OperationalDependencyEdge edge in graph.Edges)
        {
            string? dependentResource = TryNormalizeResourceNodeId(edge.DependentId);
            string? dependencyResource = TryNormalizeResourceNodeId(edge.DependencyId);

            if (dependentResource is null || dependencyResource is null)
            {
                continue;
            }

            if (scopedResources.Contains(dependentResource))
            {
                coupled.Add(dependencyResource);
            }
        }

        return coupled;
    }

    private static string? TryNormalizeResourceNodeId(string nodeId)
    {
        if (string.IsNullOrWhiteSpace(nodeId))
        {
            return null;
        }

        if (!Guid.TryParse(nodeId, out Guid parsed) || parsed == Guid.Empty)
        {
            return null;
        }

        return parsed.ToString("D").ToLowerInvariant();
    }

    private static List<string> Order(List<string> gaps) =>
        gaps.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList();
}
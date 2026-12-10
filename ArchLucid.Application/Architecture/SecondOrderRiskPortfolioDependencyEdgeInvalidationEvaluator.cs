using ArchLucid.Application.OperationalDependencies;
using ArchLucid.Contracts.Architecture;

namespace ArchLucid.Application.Architecture;

/// <summary>FND-147: operational dependency edges coupling dropped peer resources to recommended scope.</summary>
internal static class SecondOrderRiskPortfolioDependencyEdgeInvalidationEvaluator
{
    internal const int MaxEdgeTokens = 8;

    internal const int MaxTransitiveTokens = 4;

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

        HashSet<string> scopedNodes =
            SecondOrderRiskPortfolioGraphResourceNodeBinding.ResolveNodesForResources(graph, scopedResources);

        HashSet<string> droppedNodes =
            SecondOrderRiskPortfolioGraphResourceNodeBinding.ResolveNodesForResources(graph, droppedResources);

        HashSet<string> scopedCoupledNodes = BuildScopedCoupledNodes(graph, scopedNodes);
        List<string> advisoryGaps = [];
        HashSet<string> resourcesWithoutNode = new(droppedResources, StringComparer.Ordinal);

        foreach (string droppedResource in droppedResources)
        {
            if (SecondOrderRiskPortfolioGraphResourceNodeBinding.ResolveNodeIds(graph, droppedResource).Count > 0)
            {
                resourcesWithoutNode.Remove(droppedResource);
            }
        }

        AppendDirectEdgeGaps(graph, scopedNodes, droppedNodes, scopedCoupledNodes, advisoryGaps);

        if (advisoryGaps.Count < MaxEdgeTokens)
        {
            AppendTransitiveEdgeGaps(graph, droppedNodes, scopedNodes, scopedCoupledNodes, advisoryGaps);
        }

        return BuildResult(advisoryGaps, resourcesWithoutNode, hadDroppedResources: true);
    }

    private static void AppendDirectEdgeGaps(
        OperationalDependencyGraph graph,
        HashSet<string> scopedNodes,
        HashSet<string> droppedNodes,
        HashSet<string> scopedCoupledNodes,
        List<string> advisoryGaps)
    {
        foreach (OperationalDependencyEdge edge in graph.Edges)
        {
            if (!droppedNodes.Contains(edge.DependentId))
            {
                if (scopedNodes.Contains(edge.DependentId) && droppedNodes.Contains(edge.DependencyId))
                {
                    TryAddDirectGap(advisoryGaps, edge.DependentId, edge.DependencyId);
                }

                continue;
            }

            bool couplesScopedScope =
                scopedNodes.Contains(edge.DependencyId)
                || scopedCoupledNodes.Contains(edge.DependencyId);

            if (couplesScopedScope)
            {
                TryAddDirectGap(advisoryGaps, edge.DependentId, edge.DependencyId);
            }
        }
    }

    private static void AppendTransitiveEdgeGaps(
        OperationalDependencyGraph graph,
        HashSet<string> droppedNodes,
        HashSet<string> scopedNodes,
        HashSet<string> scopedCoupledNodes,
        List<string> advisoryGaps)
    {
        int transitiveCount = 0;

        foreach (string droppedNode in droppedNodes.Order(StringComparer.Ordinal))
        {
            IReadOnlyList<OperationalDependencyEdge>? traced =
                graph.TraceDependencies(droppedNode, CancellationToken.None);

            if (traced is null || traced.Count == 0)
            {
                continue;
            }

            HashSet<string> seenTargets = new(StringComparer.Ordinal);

            foreach (OperationalDependencyEdge edge in traced)
            {
                if (string.Equals(edge.DependentId, droppedNode, StringComparison.Ordinal))
                {
                    continue;
                }

                if (!scopedNodes.Contains(edge.DependencyId) && !scopedCoupledNodes.Contains(edge.DependencyId))
                {
                    continue;
                }

                if (!seenTargets.Add(edge.DependencyId))
                {
                    continue;
                }

                TryAddTransitiveGap(advisoryGaps, droppedNode, edge.DependencyId);
                transitiveCount++;

                if (transitiveCount >= MaxTransitiveTokens
                    || advisoryGaps.Count >= MaxEdgeTokens)
                {
                    return;
                }
            }
        }
    }

    private static void TryAddDirectGap(List<string> advisoryGaps, string dependentId, string dependencyId)
    {
        if (advisoryGaps.Count >= MaxEdgeTokens)
        {
            return;
        }

        string fromToken = SecondOrderRiskPortfolioGraphResourceNodeBinding.NormalizeNodeToken(dependentId);
        string toToken = SecondOrderRiskPortfolioGraphResourceNodeBinding.NormalizeNodeToken(dependencyId);
        string gap = $"portfolio_dependency_edge_invalidation:{fromToken}:{toToken}";

        if (!advisoryGaps.Contains(gap, StringComparer.Ordinal))
        {
            advisoryGaps.Add(gap);
        }
    }

    private static void TryAddTransitiveGap(List<string> advisoryGaps, string fromNodeId, string toNodeId)
    {
        if (advisoryGaps.Count >= MaxEdgeTokens)
        {
            return;
        }

        string fromToken = SecondOrderRiskPortfolioGraphResourceNodeBinding.NormalizeNodeToken(fromNodeId);
        string toToken = SecondOrderRiskPortfolioGraphResourceNodeBinding.NormalizeNodeToken(toNodeId);
        string gap = $"portfolio_dependency_edge_invalidation_transitive:{fromToken}:{toToken}";

        if (!advisoryGaps.Contains(gap, StringComparer.Ordinal))
        {
            advisoryGaps.Add(gap);
        }
    }

    private static Result BuildResult(
        List<string> advisoryGaps,
        HashSet<string> resourcesWithoutNode,
        bool hadDroppedResources)
    {
        List<string> evidenceGaps = [];

        if (resourcesWithoutNode.Count > 0)
        {
            evidenceGaps.Add("portfolio_dependency_graph_resource_unmapped");
        }

        if (advisoryGaps.Count == 0 && hadDroppedResources)
        {
            evidenceGaps.Add("portfolio_dependency_edge_unmapped_for_dropped_resources");
        }

        return new Result(Order(advisoryGaps), Order(evidenceGaps));
    }

    private static HashSet<string> BuildScopedCoupledNodes(
        OperationalDependencyGraph graph,
        HashSet<string> scopedNodes)
    {
        HashSet<string> coupled = new(StringComparer.Ordinal);

        foreach (OperationalDependencyEdge edge in graph.Edges)
        {
            if (scopedNodes.Contains(edge.DependentId))
            {
                coupled.Add(edge.DependencyId);
            }
        }

        return coupled;
    }

    private static List<string> Order(List<string> gaps) =>
        gaps.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList();
}
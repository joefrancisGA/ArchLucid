using ArchLucid.Application.OperationalDependencies;

namespace ArchLucid.Application.Architecture;

internal static class SystemicRootCausePortfolioOptionGraphTouchNodes
{
    internal static HashSet<string> Build(OperationalDependencyGraph graph, HashSet<string> optionNodes)
    {
        HashSet<string> touch = new(optionNodes, StringComparer.Ordinal);

        foreach (OperationalDependencyEdge edge in graph.Edges)
        {
            if (optionNodes.Contains(edge.DependentId))
            {
                touch.Add(edge.DependencyId);
            }

            if (optionNodes.Contains(edge.DependencyId))
            {
                touch.Add(edge.DependentId);
            }
        }

        return touch;
    }
}
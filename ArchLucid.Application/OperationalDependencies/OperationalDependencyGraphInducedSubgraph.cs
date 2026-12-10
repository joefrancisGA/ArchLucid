namespace ArchLucid.Application.OperationalDependencies;

/// <summary>Projects a sealed graph onto a bounded node set (FND-149 per-option concentration preview).</summary>
internal static class OperationalDependencyGraphInducedSubgraph
{
    internal const int MaxNodes = 64;

    internal static OperationalDependencyGraph? TryCreate(
        OperationalDependencyGraph graph,
        IReadOnlyCollection<string> nodeIds)
    {
        ArgumentNullException.ThrowIfNull(graph);
        ArgumentNullException.ThrowIfNull(nodeIds);

        if (nodeIds.Count is < 1 or > MaxNodes)
        {
            return null;
        }

        HashSet<string> included = nodeIds
            .Where(static id => !string.IsNullOrWhiteSpace(id))
            .Select(static id => id.Trim())
            .ToHashSet(StringComparer.Ordinal);

        if (included.Count == 0)
        {
            return null;
        }

        List<OperationalDependencyNode> nodes = graph.Nodes
            .Where(node => included.Contains(node.Id))
            .ToList();

        if (nodes.Count == 0)
        {
            return null;
        }

        List<OperationalDependencyEdge> edges = graph.Edges
            .Where(edge => included.Contains(edge.DependentId) && included.Contains(edge.DependencyId))
            .ToList();

        return new OperationalDependencyGraph(
            graph.Scope,
            graph.Snapshot,
            nodes,
            edges,
            discovery: graph.Discovery);
    }
}
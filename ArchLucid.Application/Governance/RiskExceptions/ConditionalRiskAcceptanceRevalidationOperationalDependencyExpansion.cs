using ArchLucid.Application.OperationalDependencies;

namespace ArchLucid.Application.Governance;

internal static class ConditionalRiskAcceptanceRevalidationOperationalDependencyExpansion
{
    internal static ConditionalRiskAcceptanceRevalidationSelector.ChangeSet Expand(
        ConditionalRiskAcceptanceRevalidationSelector.ChangeSet changes,
        OperationalDependencyGraph? graph)
    {
        ArgumentNullException.ThrowIfNull(changes);

        if (graph is null || changes.IncompleteLineage)
            return changes;

        HashSet<string> nodeIds = new(
            graph.Nodes.Select(static node => node.Id),
            StringComparer.Ordinal);

        if (nodeIds.Count == 0)
            return changes;

        HashSet<string> resources = new(changes.TouchedResources, StringComparer.OrdinalIgnoreCase);
        HashSet<string> surfaces = new(changes.TouchedSurfaceTokens, StringComparer.Ordinal);
        List<string> seeds = [];

        foreach (string resource in changes.TouchedResources)
        {
            if (nodeIds.Contains(resource))
                seeds.Add(resource);
        }

        foreach (string surface in changes.TouchedSurfaceTokens)
        {
            if (nodeIds.Contains(surface))
                seeds.Add(surface);
        }

        if (seeds.Count == 0)
            return changes;

        ILookup<string, string> reverseDependents = graph.Edges.ToLookup(
            static edge => edge.DependencyId,
            static edge => edge.DependentId,
            StringComparer.Ordinal);

        foreach (string seed in seeds.Distinct(StringComparer.Ordinal))
        {
            surfaces.Add(seed);
            ExpandReverseDependents(seed, reverseDependents, surfaces);
            ExpandForwardDependencies(graph, seed, surfaces);
        }

        return new ConditionalRiskAcceptanceRevalidationSelector.ChangeSet(
            changes.TouchedFindings,
            changes.TouchedControls,
            Order(resources),
            Order(surfaces),
            changes.CurrentPolicyRevision,
            changes.AtTick,
            changes.IncompleteLineage,
            changes.ConfirmedResourceReplacements);
    }

    private static void ExpandReverseDependents(
        string seed,
        ILookup<string, string> reverseDependents,
        HashSet<string> surfaces)
    {
        Queue<string> pending = new();
        HashSet<string> visited = new(StringComparer.Ordinal) { seed };
        pending.Enqueue(seed);

        while (pending.TryDequeue(out string? current))
        {
            foreach (string dependent in reverseDependents[current])
            {
                if (!visited.Add(dependent))
                    continue;

                surfaces.Add(dependent);
                pending.Enqueue(dependent);
            }
        }
    }

    private static void ExpandForwardDependencies(
        OperationalDependencyGraph graph,
        string seed,
        HashSet<string> surfaces)
    {
        IReadOnlyList<OperationalDependencyEdge>? edges = graph.TraceDependencies(seed, CancellationToken.None);

        if (edges is null)
            return;

        foreach (OperationalDependencyEdge edge in edges)
        {
            surfaces.Add(edge.DependencyId);
            surfaces.Add(edge.DependentId);
        }
    }

    private static IReadOnlyList<string> Order(HashSet<string> values) =>
        values.OrderBy(static value => value, StringComparer.Ordinal).ToArray();
}
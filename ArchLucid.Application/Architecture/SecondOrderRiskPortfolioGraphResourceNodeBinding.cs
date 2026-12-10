using ArchLucid.Application.OperationalDependencies;

namespace ArchLucid.Application.Architecture;

/// <summary>Maps portfolio cloud resource GUIDs onto operational dependency graph node ids (FND-147 slice 9).</summary>
internal static class SecondOrderRiskPortfolioGraphResourceNodeBinding
{
    internal static HashSet<string> ResolveNodeIds(OperationalDependencyGraph graph, string resourceKey)
    {
        HashSet<string> matches = new(StringComparer.Ordinal);

        if (!Guid.TryParse(resourceKey, out Guid parsed) || parsed == Guid.Empty)
        {
            return matches;
        }

        string guidLower = parsed.ToString("D").ToLowerInvariant();
        string inventoryPrefix = $"inventory:{parsed:D}";

        foreach (OperationalDependencyNode node in graph.Nodes)
        {
            if (string.Equals(node.Id, guidLower, StringComparison.OrdinalIgnoreCase)
                || string.Equals(node.Id, parsed.ToString("D"), StringComparison.OrdinalIgnoreCase))
            {
                matches.Add(node.Id);
            }

            if (string.Equals(node.Id, inventoryPrefix, StringComparison.OrdinalIgnoreCase)
                || string.Equals(node.Id, $"inventory:{guidLower}", StringComparison.OrdinalIgnoreCase))
            {
                matches.Add(node.Id);
            }
        }

        return matches;
    }

    internal static HashSet<string> ResolveNodesForResources(
        OperationalDependencyGraph graph,
        IEnumerable<string> resourceKeys)
    {
        HashSet<string> nodes = new(StringComparer.Ordinal);

        foreach (string resourceKey in resourceKeys)
        {
            foreach (string nodeId in ResolveNodeIds(graph, resourceKey))
            {
                nodes.Add(nodeId);
            }
        }

        return nodes;
    }

    internal static string NormalizeNodeToken(string nodeId)
    {
        if (Guid.TryParse(nodeId, out Guid parsed) && parsed != Guid.Empty)
        {
            return parsed.ToString("D").ToLowerInvariant();
        }

        return nodeId.Trim();
    }
}
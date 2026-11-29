using ArchLucid.Contracts.Persistence.Graph;

namespace ArchLucid.Application.InfraEvidence.Mermaid;

/// <summary>
///     Drops same-RG collocation guesses when a cited hop already explains the source node, and removes
///     cross-resource-group edges that lack a cited hop (IDX-03).
/// </summary>
internal static class AzureInventorySnapshotUncitedCollocationPruner
{
    public static void Prune(
        IReadOnlyList<GraphNode> nodes,
        List<GraphEdge> edges,
        HashSet<string> edgeKeys)
    {
        ArgumentNullException.ThrowIfNull(nodes);
        ArgumentNullException.ThrowIfNull(edges);
        ArgumentNullException.ThrowIfNull(edgeKeys);

        var resourceGroupByNodeId = BuildResourceGroupIndex(nodes);
        HashSet<int> removeIndexes = [];

        for (int index = 0; index < edges.Count; index++)
        {
            GraphEdge edge = edges[index];

            if (AzureInventorySnapshotCitedHopPredicate.IsUncitedCollocationGuess(edge)
                && AzureInventorySnapshotCitedHopPredicate.HasCitedHopFrom(edges, edge.FromNodeId))
            {
                removeIndexes.Add(index);
                continue;
            }

            if (!IsSameResourceGroup(edge, resourceGroupByNodeId)
                && !AzureInventorySnapshotCitedHopPredicate.IsCitedHop(edge))
            {
                removeIndexes.Add(index);
            }
        }

        foreach (int index in removeIndexes.OrderByDescending(value => value))
        {
            edges.RemoveAt(index);
        }

        if (removeIndexes.Count > 0)
        {
            AzureInventorySnapshotGraphEdgeRoleDeduplicator.Deduplicate(edges, edgeKeys);
        }
    }

    private static Dictionary<string, (string? GroupName, string? GroupId)> BuildResourceGroupIndex(
        IReadOnlyList<GraphNode> nodes)
    {
        Dictionary<string, (string?, string?)> index = new(StringComparer.Ordinal);

        foreach (GraphNode node in nodes)
        {
            string? group = node.Properties.GetValueOrDefault("arm.resourceGroup");
            string? groupId = AzureInventorySnapshotResourceGroupScope.Resolve(
                node.Properties.GetValueOrDefault("arm.id"),
                node.Properties.GetValueOrDefault("arm.subscriptionId"),
                group);

            if (!string.IsNullOrWhiteSpace(group) || groupId is not null)
            {
                index[node.NodeId] = (group, groupId);
            }
        }

        return index;
    }

    private static bool IsSameResourceGroup(
        GraphEdge edge,
        IReadOnlyDictionary<string, (string? GroupName, string? GroupId)> resourceGroupByNodeId)
    {
        if (!resourceGroupByNodeId.TryGetValue(edge.FromNodeId, out var fromGroup)
            || !resourceGroupByNodeId.TryGetValue(edge.ToNodeId, out var toGroup))
        {
            return true;
        }

        if (fromGroup.GroupId is not null && toGroup.GroupId is not null)
        {
            return string.Equals(fromGroup.GroupId, toGroup.GroupId, StringComparison.OrdinalIgnoreCase);
        }

        return string.IsNullOrWhiteSpace(fromGroup.GroupName)
               || string.IsNullOrWhiteSpace(toGroup.GroupName)
               || string.Equals(fromGroup.GroupName, toGroup.GroupName, StringComparison.OrdinalIgnoreCase);
    }
}

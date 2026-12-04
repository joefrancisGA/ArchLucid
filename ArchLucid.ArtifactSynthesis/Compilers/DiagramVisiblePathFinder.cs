using ArchLucid.ArtifactSynthesis.Models;

namespace ArchLucid.ArtifactSynthesis.Compilers;

/// <summary>
/// Shortest path on diagram-visible edges only (skips layout-only <c>~~~</c> links).
/// </summary>
public static class DiagramVisiblePathFinder
{
    public static DiagramVisiblePathResult? TryFindShortestPath(
        IReadOnlyCollection<string> nodeIds,
        IReadOnlyList<DiagramEdge> edges,
        string? fromNodeId,
        string? toNodeId)
    {
        ArgumentNullException.ThrowIfNull(nodeIds);
        ArgumentNullException.ThrowIfNull(edges);

        string start = fromNodeId?.Trim() ?? string.Empty;
        string end = toNodeId?.Trim() ?? string.Empty;

        if (start.Length == 0 || end.Length == 0)
        {
            return null;
        }

        if (string.Equals(start, end, StringComparison.Ordinal))
        {
            return new DiagramVisiblePathResult
            {
                NodeIds = [start],
                EdgeKeys = [],
            };
        }

        HashSet<string> allowedNodes = nodeIds
            .Where(static id => !string.IsNullOrWhiteSpace(id))
            .Select(static id => id.Trim())
            .ToHashSet(StringComparer.Ordinal);

        if (!allowedNodes.Contains(start) || !allowedNodes.Contains(end))
        {
            return null;
        }

        Dictionary<string, List<(string Neighbor, string EdgeKey)>> adjacency = new(StringComparer.Ordinal);

        foreach (DiagramEdge edge in DiagramEdgeVisibility.VisibleEdges(edges))
        {
            string from = edge.FromNodeId?.Trim() ?? string.Empty;
            string to = edge.ToNodeId?.Trim() ?? string.Empty;

            if (from.Length == 0 || to.Length == 0)
            {
                continue;
            }

            if (!allowedNodes.Contains(from) || !allowedNodes.Contains(to))
            {
                continue;
            }

            string edgeKey = FormatEdgeKey(from, to);
            AddNeighbor(adjacency, from, to, edgeKey);
            AddNeighbor(adjacency, to, from, edgeKey);
        }

        if (!adjacency.ContainsKey(start))
        {
            return null;
        }

        Queue<string> queue = new();
        Dictionary<string, string?> parentNode = new(StringComparer.Ordinal);
        Dictionary<string, string?> parentEdgeKey = new(StringComparer.Ordinal);
        HashSet<string> visited = new(StringComparer.Ordinal) { start };
        parentNode[start] = null;
        parentEdgeKey[start] = null;
        queue.Enqueue(start);

        while (queue.Count > 0)
        {
            string current = queue.Dequeue();

            if (string.Equals(current, end, StringComparison.Ordinal))
            {
                return BuildResult(end, parentNode, parentEdgeKey);
            }

            if (!adjacency.TryGetValue(current, out List<(string Neighbor, string EdgeKey)>? neighbors))
            {
                continue;
            }

            foreach ((string neighbor, string edgeKey) in neighbors)
            {
                if (visited.Contains(neighbor))
                {
                    continue;
                }

                visited.Add(neighbor);
                parentNode[neighbor] = current;
                parentEdgeKey[neighbor] = edgeKey;
                queue.Enqueue(neighbor);
            }
        }

        return null;
    }

    public static string FormatEdgeKey(string fromNodeId, string toNodeId)
    {
        string from = fromNodeId.Trim();
        string to = toNodeId.Trim();
        string[] ordered = string.CompareOrdinal(from, to) <= 0 ? [from, to] : [to, from];

        return $"{ordered[0]}::{ordered[1]}";
    }

    private static void AddNeighbor(
        Dictionary<string, List<(string Neighbor, string EdgeKey)>> adjacency,
        string from,
        string to,
        string edgeKey)
    {
        if (!adjacency.TryGetValue(from, out List<(string Neighbor, string EdgeKey)>? neighbors))
        {
            neighbors = [];
            adjacency[from] = neighbors;
        }

        neighbors.Add((to, edgeKey));
    }

    private static DiagramVisiblePathResult BuildResult(
        string end,
        IReadOnlyDictionary<string, string?> parentNode,
        IReadOnlyDictionary<string, string?> parentEdgeKey)
    {
        List<string> nodes = [];
        List<string> edgeKeys = [];
        string? walk = end;

        while (walk != null)
        {
            nodes.Add(walk);
            walk = parentNode.TryGetValue(walk, out string? parent) ? parent : null;
        }

        nodes.Reverse();

        for (int index = 1; index < nodes.Count; index++)
        {
            string child = nodes[index];
            string? edgeKey = parentEdgeKey.TryGetValue(child, out string? key) ? key : null;

            if (!string.IsNullOrWhiteSpace(edgeKey))
            {
                edgeKeys.Add(edgeKey);
            }
        }

        return new DiagramVisiblePathResult
        {
            NodeIds = nodes,
            EdgeKeys = edgeKeys,
        };
    }
}
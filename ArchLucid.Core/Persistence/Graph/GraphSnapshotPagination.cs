using ArchLucid.Contracts.Persistence.Graph;
using ArchLucid.Core.Pagination;

namespace ArchLucid.Core.Persistence.Graph;

/// <summary>
///     Slices <see cref="GraphSnapshot.Nodes" /> with stable list order; edges are restricted to the page’s node id set.
/// </summary>
public static class GraphSnapshotPagination
{
    public static GraphSnapshotNodesPage CreatePage(GraphSnapshot snapshot, int page, int pageSize)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        (int safePage, int safeSize) = PaginationDefaults.Normalize(page, pageSize);
        IReadOnlyList<GraphNode> allNodes = snapshot.Nodes;
        int total = allNodes.Count;
        int skip = PaginationDefaults.ToSkip(safePage, safeSize);
        List<GraphNode> slice = allNodes.Skip(skip).Take(safeSize).ToList();
        // Match identifiers the same way graph validation does, without changing stored IDs.
        HashSet<string> ids = slice.Select(static n => NormalizeNodeId(n.NodeId))
            .Where(static id => id.Length > 0)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        List<GraphEdge> edges = snapshot.Edges
            .Where(e => ids.Contains(NormalizeNodeId(e.FromNodeId)) && ids.Contains(NormalizeNodeId(e.ToNodeId)))
            .ToList();

        return new GraphSnapshotNodesPage
        {
            Page = safePage,
            PageSize = safeSize,
            TotalNodes = total,
            HasMore = (long)safePage * safeSize < total,
            Nodes = slice,
            Edges = edges
        };
    }

    private static string NormalizeNodeId(string? nodeId) => nodeId?.Trim() ?? string.Empty;
}

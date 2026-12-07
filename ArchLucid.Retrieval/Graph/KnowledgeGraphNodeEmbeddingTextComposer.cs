using ArchLucid.Contracts.Persistence.Graph;
using ArchLucid.Retrieval.Models;

namespace ArchLucid.Retrieval.Graph;

/// <summary>Deterministic graph-node embedding text per ADR 0036.</summary>
public static class KnowledgeGraphNodeEmbeddingTextComposer
{
    public static string Compose(GraphNode node)
    {
        ArgumentNullException.ThrowIfNull(node);

        string nodeType = string.IsNullOrWhiteSpace(node.NodeType)
            ? "Node type was not stored."
            : node.NodeType.Trim();
        string label = string.IsNullOrWhiteSpace(node.Label)
            ? "Node name was not stored."
            : node.Label.Trim();
        string category = string.IsNullOrWhiteSpace(node.Category) ? string.Empty : node.Category.Trim();
        string reasoning = string.IsNullOrWhiteSpace(node.ReasoningTrace) ? string.Empty : node.ReasoningTrace.Trim();

        if (string.IsNullOrWhiteSpace(category))
            return $"{nodeType}: {label}. {reasoning}".Trim();

        return $"{nodeType}: {label} ({category}). {reasoning}".Trim();
    }

    public static string BuildDocumentId(Guid graphSnapshotId, string nodeId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nodeId);

        return $"graph-{graphSnapshotId:N}-node-{SanitizeNodeId(nodeId)}";
    }

    public static string BuildChunkId(Guid graphSnapshotId, string nodeId)
    {
        return RetrievalChunk.BuildId(BuildDocumentId(graphSnapshotId, nodeId), 0);
    }

    public static bool TryParseGraphSnapshotId(string? documentId, out Guid graphSnapshotId)
    {
        graphSnapshotId = Guid.Empty;

        if (string.IsNullOrWhiteSpace(documentId))
            return false;

        ReadOnlySpan<char> span = documentId.AsSpan();

        if (!span.StartsWith("graph-", StringComparison.OrdinalIgnoreCase))
            return false;

        ReadOnlySpan<char> graphDocumentBody = span["graph-".Length..];
        int separator = graphDocumentBody.IndexOf("-node-", StringComparison.OrdinalIgnoreCase);

        return separator > 0 && Guid.TryParse(graphDocumentBody[..separator], out graphSnapshotId);
    }

    private static string SanitizeNodeId(string nodeId)
    {
        return nodeId.Trim().Replace(" ", "-");
    }
}

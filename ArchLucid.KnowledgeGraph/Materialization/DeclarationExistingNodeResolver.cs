using ArchLucid.KnowledgeGraph.Models;

namespace ArchLucid.KnowledgeGraph.Materialization;

/// <summary>
///     Resolves already-materialized declaration nodes by NodeId, label, or cloud identity keys (DX-69, DX-74).
///     Does not invent hops — returns null when no unique identity or label resolves on the snapshot.
/// </summary>
public static class DeclarationExistingNodeResolver
{
    private static readonly string[] IdentityKeys =
    [
        "resourceId",
        "armResourceId",
        "azureResourceId",
        "id",
        "tf.id",
        "tf.resource_id",
        "name",
        "tf.name",
        "tf.bucket",
        "bucket",
        "tf.secret_id",
        "secret_id",
        "tf.identifier",
        "tf.account_id",
        "principalId",
        "tf.principal_id",
    ];

    public static GraphNode? FindExistingDeclaredNode(IReadOnlyList<GraphNode> nodes, string? declaredId)
    {
        ArgumentNullException.ThrowIfNull(nodes);

        if (string.IsNullOrWhiteSpace(declaredId))
            return null;

        string needle = declaredId.Trim();

        GraphNode? resourceMatch = null;
        bool ambiguousResource = false;
        GraphNode? labelMatch = null;
        bool ambiguousLabel = false;

        foreach (GraphNode node in nodes)
        {
            if (node is null || !IsResolvableNodeType(node.NodeType))
                continue;

            if (IdsEqual(node.NodeId, needle))
                return node;

            if (MatchesResourceIdentity(node, needle))
            {
                ambiguousResource |= resourceMatch is not null;
                resourceMatch ??= node;
            }

            if (IdsEqual(node.Label, needle))
            {
                ambiguousLabel |= labelMatch is not null;
                labelMatch ??= node;
            }
        }

        if (resourceMatch is not null)
            return ambiguousResource ? null : resourceMatch;

        return ambiguousLabel ? null : labelMatch;
    }

    public static bool NodeMatchesDeclaredId(GraphNode node, string? declaredId)
    {
        ArgumentNullException.ThrowIfNull(node);

        if (string.IsNullOrWhiteSpace(declaredId))
            return false;

        string needle = declaredId.Trim();

        return IdsEqual(node.NodeId, needle)
               || IdsEqual(node.Label, needle)
               || MatchesResourceIdentity(node, needle);
    }

    private static bool MatchesResourceIdentity(GraphNode node, string needle)
    {
        foreach (string key in IdentityKeys)
        {
            if (TryReadProperty(node.Properties, key, out string value) && IdsEqual(value, needle))
                return true;
        }

        return TerraformResourceAddressMatcher.NodeMatchesTerraformResourceAddress(node, needle);
    }

    public static bool TryReadProperty(
        IReadOnlyDictionary<string, string>? properties,
        string key,
        out string value)
    {
        value = string.Empty;

        if (properties is null)
            return false;

        if (!GraphNodePropertyReader.TryGetPropertyValue(properties, key, out string? raw)
            || string.IsNullOrWhiteSpace(raw))
        {
            return false;
        }

        value = raw.Trim();
        return true;
    }

    public static bool IdsEqual(string? left, string? right)
    {
        if (string.IsNullOrWhiteSpace(left) || string.IsNullOrWhiteSpace(right))
            return false;

        return string.Equals(left.Trim(), right.Trim(), StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsResolvableNodeType(string? nodeType)
    {
        return string.Equals(nodeType, GraphNodeTypes.TopologyResource, StringComparison.OrdinalIgnoreCase)
            || string.Equals(nodeType, GraphNodeTypes.SecurityBaseline, StringComparison.OrdinalIgnoreCase)
            || string.Equals(nodeType, GraphNodeTypes.PolicyControl, StringComparison.OrdinalIgnoreCase);
    }
}

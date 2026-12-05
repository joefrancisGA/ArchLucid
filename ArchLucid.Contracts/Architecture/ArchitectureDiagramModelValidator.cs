namespace ArchLucid.Contracts.Architecture;

/// <summary>
///     Validates structured diagram models used as review input (AS-006).
/// </summary>
public static class ArchitectureDiagramModelValidator
{
    public static bool TryValidate(
        ArchitectureDiagramModelRecord? model,
        out string? failureReason)
    {
        if (model is null)
        {
            failureReason = "Structured diagram model deserialized to null.";
            return false;
        }

        if (model.Nodes.Any(static node => node is null)
            || model.Edges.Any(static edge => edge is null)
            || model.Subgraphs.Any(static subgraph => subgraph is null))
        {
            failureReason = "Structured diagram arrays must not contain null entries.";
            return false;
        }

        Dictionary<string, string?> subgraphParents = new(StringComparer.OrdinalIgnoreCase);

        foreach (ArchitectureDiagramSubgraphRecord subgraph in model.Subgraphs)
        {
            if (!ArchitectureDiagramModelIdRules.IsValidStableId(subgraph.Id))
            {
                failureReason = $"Structured diagram subgraph id '{subgraph.Id}' is invalid.";
                return false;
            }

            string? parentId = string.IsNullOrWhiteSpace(subgraph.ParentSubgraphId)
                ? null
                : subgraph.ParentSubgraphId.Trim();

            if (!subgraphParents.TryAdd(subgraph.Id.Trim(), parentId))
            {
                failureReason = $"Structured diagram subgraph id '{subgraph.Id}' is duplicated.";
                return false;
            }
        }

        foreach (ArchitectureDiagramSubgraphRecord subgraph in model.Subgraphs)
        {
            if (!string.IsNullOrWhiteSpace(subgraph.ParentSubgraphId)
                && !subgraphParents.ContainsKey(subgraph.ParentSubgraphId.Trim()))
            {
                failureReason = $"Structured diagram subgraph '{subgraph.Id}' references unknown parent '{subgraph.ParentSubgraphId}'.";
                return false;
            }
        }

        if (!TryValidateSubgraphParentChains(subgraphParents, out failureReason))
            return false;

        HashSet<string> nodeIds = new(StringComparer.OrdinalIgnoreCase);

        foreach (ArchitectureDiagramNodeRecord node in model.Nodes)
        {
            if (!ArchitectureDiagramModelIdRules.IsValidStableId(node.Id))
            {
                failureReason = $"Structured diagram node id '{node.Id}' is invalid.";
                return false;
            }

            if (!nodeIds.Add(node.Id.Trim()))
            {
                failureReason = $"Structured diagram node id '{node.Id}' is duplicated.";
                return false;
            }

            if (!string.IsNullOrWhiteSpace(node.SubgraphId)
                && !subgraphParents.ContainsKey(node.SubgraphId.Trim()))
            {
                failureReason = $"Structured diagram node '{node.Id}' references unknown subgraph '{node.SubgraphId}'.";
                return false;
            }

            if (!ArchitectureDiagramNodeKindRules.IsAllowedKind(node.Kind))
            {
                failureReason = $"Structured diagram node kind '{node.Kind}' is invalid.";
                return false;
            }
        }

        HashSet<string> edgeIds = new(StringComparer.OrdinalIgnoreCase);

        foreach (ArchitectureDiagramEdgeRecord edge in model.Edges)
        {
            if (!ArchitectureDiagramModelIdRules.IsValidStableId(edge.Id))
            {
                failureReason = $"Structured diagram edge id '{edge.Id}' is invalid.";
                return false;
            }

            if (!edgeIds.Add(edge.Id.Trim()))
            {
                failureReason = $"Structured diagram edge id '{edge.Id}' is duplicated.";
                return false;
            }

            if (string.IsNullOrWhiteSpace(edge.SourceId) || string.IsNullOrWhiteSpace(edge.TargetId))
            {
                failureReason = "Structured diagram edges require sourceId and targetId.";
                return false;
            }

            if (!nodeIds.Contains(edge.SourceId.Trim()) || !nodeIds.Contains(edge.TargetId.Trim()))
            {
                failureReason = "Structured diagram edge references an unknown node id.";
                return false;
            }
        }

        failureReason = null;
        return true;
    }

    private static bool TryValidateSubgraphParentChains(
        Dictionary<string, string?> subgraphParents,
        out string? failureReason)
    {
        HashSet<string> completed = new(StringComparer.OrdinalIgnoreCase);
        HashSet<string> chain = new(StringComparer.OrdinalIgnoreCase);

        foreach (string id in subgraphParents.Keys)
        {
            for (string? current = id; current is not null && !completed.Contains(current); current = subgraphParents[current])
            {
                if (!chain.Add(current))
                {
                    failureReason = $"Structured diagram subgraph hierarchy contains a cycle at '{current}'.";
                    return false;
                }
            }

            // A chain is complete once it reaches a root or a previously validated parent.
            completed.UnionWith(chain);
            chain.Clear();
        }

        failureReason = null;
        return true;
    }
}

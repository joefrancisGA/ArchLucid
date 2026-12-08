using ArchLucid.ArtifactSynthesis.Models;
using ArchLucid.Contracts.Persistence.Graph;
using ArchLucid.Core.AzureExtractor;
using ArchLucid.KnowledgeGraph;
using ArchLucid.KnowledgeGraph.Inventory;
using InventoryDataFlowStageResolver = ArchLucid.KnowledgeGraph.Inventory.AzureInventoryDataFlowStageResolver;

namespace ArchLucid.ArtifactSynthesis.Compilers;

/// <summary>
///     Appends inventory data-flow floor gap captions to the diagram AST (inventory FND-190).
/// </summary>
internal static class InventoryDiagramDataFlowFloorGapCaptionApplier
{
    public static void Apply(DiagramAst ast, GraphSnapshot graph, IReadOnlySet<string> paintedGraphNodeIds)
    {
        ArgumentNullException.ThrowIfNull(ast);
        ArgumentNullException.ThrowIfNull(graph);
        ArgumentNullException.ThrowIfNull(paintedGraphNodeIds);

        Dictionary<string, GraphNode> nodesById = graph.Nodes.ToDictionary(
            node => node.NodeId,
            StringComparer.Ordinal);

        HashSet<string> canvasArmIds = BuildCanvasArmIds(ast);
        HashSet<string> paintedEdgeKeys = BuildPaintedEdgeKeys(graph, nodesById, paintedGraphNodeIds, canvasArmIds);

        IReadOnlyList<AzureInventoryDataFlowFloorResource> resources = BuildFloorResources(graph);
        IReadOnlyList<AzureInventoryDataFlowFloorRelationship> relationships =
            BuildFloorRelationships(graph, nodesById);

        IReadOnlyList<AzureInventoryDataFlowFloorGap> gaps = AzureInventoryDataFlowFloorOracle.FindGaps(
            resources,
            relationships,
            canvasArmIds,
            paintedEdgeKeys);

        if (gaps.Count is 0)
        {
            return;
        }

        foreach (AzureInventoryDataFlowFloorGap gap in gaps)
        {
            ast.CaptionLines.Add(FormatGapCaption(gap));
        }
    }

    private static HashSet<string> BuildCanvasArmIds(DiagramAst ast)
    {
        HashSet<string> canvasArmIds = new(StringComparer.OrdinalIgnoreCase);

        foreach (DiagramNode node in ast.Nodes)
        {
            if (!string.IsNullOrWhiteSpace(node.ArmResourceId))
            {
                canvasArmIds.Add(node.ArmResourceId.Trim());
            }
        }

        return canvasArmIds;
    }

    private static HashSet<string> BuildPaintedEdgeKeys(
        GraphSnapshot graph,
        IReadOnlyDictionary<string, GraphNode> nodesById,
        IReadOnlySet<string> paintedGraphNodeIds,
        IReadOnlySet<string> canvasArmIds)
    {
        HashSet<string> paintedEdgeKeys = new(StringComparer.OrdinalIgnoreCase);

        foreach (GraphEdge edge in graph.Edges)
        {
            if (!DiagramDataFlowEdgeFilter.IncludeEdge(edge))
            {
                continue;
            }

            if (!paintedGraphNodeIds.Contains(edge.FromNodeId)
                || !paintedGraphNodeIds.Contains(edge.ToNodeId))
            {
                continue;
            }

            if (!TryResolveArmId(nodesById, edge.FromNodeId, out string? fromArmId)
                || !TryResolveArmId(nodesById, edge.ToNodeId, out string? toArmId))
            {
                continue;
            }

            if (!canvasArmIds.Contains(fromArmId) || !canvasArmIds.Contains(toArmId))
            {
                continue;
            }

            string associationType = ResolveAssociationType(edge);

            paintedEdgeKeys.Add(
                AzureInventoryDataFlowFloorOracle.BuildEdgeKey(fromArmId, associationType, toArmId));
        }

        return paintedEdgeKeys;
    }

    private static IReadOnlyList<AzureInventoryDataFlowFloorResource> BuildFloorResources(GraphSnapshot graph)
    {
        List<AzureInventoryDataFlowFloorResource> resources = [];

        foreach (GraphNode node in graph.Nodes)
        {
            if (!DiagramAstGraphNodeClassifier.IsTopologyResource(node)
                && !DiagramAstGraphNodeClassifier.IsExternalSourceNode(node))
            {
                continue;
            }

            string armId = DiagramAstGraphNodeClassifier.ReadArmId(node);
            string armType = DiagramAstGraphNodeClassifier.ReadArmType(node);
            bool isExternalSource = DiagramAstGraphNodeClassifier.IsExternalSourceNode(node);
            string? stage = InventoryDataFlowStageResolver.Resolve(node);

            if (!isExternalSource
                && !string.Equals(stage, AzureInventoryDataFlowStageNames.Source, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            resources.Add(
                new AzureInventoryDataFlowFloorResource
                {
                    ResourceId = armId,
                    ArmType = armType,
                    IsExternalSource = isExternalSource,
                });
        }

        return resources;
    }

    private static IReadOnlyList<AzureInventoryDataFlowFloorRelationship> BuildFloorRelationships(
        GraphSnapshot graph,
        IReadOnlyDictionary<string, GraphNode> nodesById)
    {
        List<AzureInventoryDataFlowFloorRelationship> relationships = [];

        foreach (GraphEdge edge in graph.Edges)
        {
            if (!DiagramDataFlowEdgeFilter.IncludeEdge(edge))
            {
                continue;
            }

            if (!TryResolveArmId(nodesById, edge.FromNodeId, out string? fromArmId)
                || !TryResolveArmId(nodesById, edge.ToNodeId, out string? toArmId))
            {
                continue;
            }

            nodesById.TryGetValue(edge.FromNodeId, out GraphNode? fromNode);
            nodesById.TryGetValue(edge.ToNodeId, out GraphNode? toNode);

            relationships.Add(
                new AzureInventoryDataFlowFloorRelationship
                {
                    FromResourceId = fromArmId,
                    ToResourceId = toArmId,
                    AssociationType = ResolveAssociationType(edge),
                    InferenceSource = edge.InferenceSource,
                    FromArmType = fromNode is null
                        ? null
                        : DiagramAstGraphNodeClassifier.ReadArmType(fromNode),
                    ToArmType = toNode is null ? null : DiagramAstGraphNodeClassifier.ReadArmType(toNode),
                });
        }

        return relationships;
    }

    private static bool TryResolveArmId(
        IReadOnlyDictionary<string, GraphNode> nodesById,
        string graphNodeId,
        out string armId)
    {
        armId = string.Empty;

        if (!nodesById.TryGetValue(graphNodeId, out GraphNode? node))
        {
            return false;
        }

        armId = DiagramAstGraphNodeClassifier.ReadArmId(node);

        return !string.IsNullOrWhiteSpace(armId);
    }

    private static string ResolveAssociationType(GraphEdge edge)
    {
        if (!string.IsNullOrWhiteSpace(edge.EdgeType))
        {
            return edge.EdgeType.Trim();
        }

        if (!string.IsNullOrWhiteSpace(edge.InferenceSource))
        {
            return edge.InferenceSource.Trim();
        }

        return edge.Label?.Trim() ?? string.Empty;
    }

    private static string FormatGapCaption(AzureInventoryDataFlowFloorGap gap)
    {
        string kindLabel = gap.Kind switch
        {
            AzureInventoryDataFlowFloorGapKind.SourceCard => "source card",
            AzureInventoryDataFlowFloorGapKind.MovementEdge => "movement edge",
            AzureInventoryDataFlowFloorGapKind.StoreReachHop => "store-reaching hop",
            _ => "data-flow floor item",
        };

        if (string.IsNullOrWhiteSpace(gap.RelatedResourceId))
        {
            return $"{AzureInventoryDataFlowFloorCaptions.InsufficientEvidence}: missing {kindLabel} {gap.SubjectId}";
        }

        string association = string.IsNullOrWhiteSpace(gap.AssociationType)
            ? "relationship"
            : gap.AssociationType;

        return
            $"{AzureInventoryDataFlowFloorCaptions.InsufficientEvidence}: missing {kindLabel} {gap.SubjectId} -> {gap.RelatedResourceId} ({association})";
    }
}
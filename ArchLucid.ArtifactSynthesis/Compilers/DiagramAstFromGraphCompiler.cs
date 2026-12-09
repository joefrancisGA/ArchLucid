using ArchLucid.ArtifactSynthesis.Interfaces;
using ArchLucid.ArtifactSynthesis.Models;
using ArchLucid.ArtifactSynthesis.Renderers;
using ArchLucid.Contracts.Persistence.Graph;
using ArchLucid.Core.AzureExtractor;
using ArchLucid.KnowledgeGraph;
using InventoryDataFlowStageResolver = ArchLucid.KnowledgeGraph.Inventory.AzureInventoryDataFlowStageResolver;

namespace ArchLucid.ArtifactSynthesis.Compilers;

public sealed class DiagramAstFromGraphCompiler : IDiagramAstFromGraphCompiler
{
    private readonly DiagramSubgraphPlanner subgraphPlanner = new();

    public DiagramAst Compile(GraphSnapshot graph, DiagramMode mode, DiagramAstCompileOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(graph);

        options ??= new DiagramAstCompileOptions();

        IReadOnlyDictionary<string, DiagramQuestionableAttention> policyQuestionableNodes =
            options.AssignedPolicyPackRuleKeys is { Count: > 0 }
                ? InventoryDiagramQuestionableAttentionResolver.Resolve(
                    graph,
                    options.AssignedPolicyPackRuleKeys)
                : new Dictionary<string, DiagramQuestionableAttention>(StringComparer.Ordinal);

        bool isDataFlowMode = mode == DiagramMode.DataFlow;
        bool isDataArchitectureMode = mode == DiagramMode.DataArchitecture;
        bool isSecureNowDataMode = isDataFlowMode || isDataArchitectureMode;

        List<GraphNode> allTopologyNodes = graph.Nodes
            .Where(DiagramAstGraphNodeClassifier.IsTopologyResource)
            .OrderBy(DiagramAstGraphNodeClassifier.ReadArmId, StringComparer.Ordinal)
            .ToList();

        bool executiveSparseResourceFallback = false;
        List<GraphNode> topologyNodes = ApplyModeNodeFilter(
            graph,
            allTopologyNodes.ToList(),
            mode,
            options,
            ref executiveSparseResourceFallback);

        if (isDataArchitectureMode)
        {
            topologyNodes = DataFlowPlacementEndpointIncluder.Include(graph, topologyNodes);
        }

        if (mode == DiagramMode.Avd)
        {
            topologyNodes = InventoryDiagramAvdViewFilter.IncludeAvdDiagramNodes(graph, topologyNodes);
        }
        else if (!(mode == DiagramMode.FullSubscription && options.IncludeAvdAssets)
                 && InventoryDiagramAvdViewFilter.ShouldApply(mode))
        {
            topologyNodes = InventoryDiagramAvdViewFilter.ExcludeAvdOnlyNodes(graph, topologyNodes);
        }

        if (mode != DiagramMode.BusinessContinuity)
        {
            topologyNodes = DiagramRecoveryServicesVaultFilter.Exclude(topologyNodes);
        }

        if (mode == DiagramMode.BusinessContinuity)
        {
            topologyNodes = ExpandBusinessContinuityNodes(graph, topologyNodes);
        }
        else if (options.IncludeRecoveryServices)
        {
            topologyNodes = DiagramRecoveryServicesIncluder.Include(graph, topologyNodes);
        }

        if (isDataFlowMode)
        {
            topologyNodes = DataFlowEvidenceEndpointIncluder.Include(graph, topologyNodes);
            topologyNodes = DataFlowPlacementEndpointIncluder.Include(graph, topologyNodes);
            topologyNodes = DataFlowTraversalHopEndpointIncluder.Include(graph, topologyNodes);
        }
        else if (!isSecureNowDataMode)
        {
            topologyNodes = ExecutiveVnetPeeringEndpointIncluder.Include(graph, topologyNodes, mode);
            topologyNodes = InventoryConnectionEndpointIncluder.Include(graph, topologyNodes, mode);
        }

        if (HidePrivateEndpointCards(mode, options))
        {
            topologyNodes = NetworkDiagramNodeFilter.ExcludePrivateEndpoints(topologyNodes);
        }

        HashSet<string> includedNodeIds = topologyNodes
            .Select(node => node.NodeId)
            .ToHashSet(StringComparer.Ordinal);

        List<GraphEdge> includedEdges = graph.Edges
            .Where(edge =>
                edge.Weight >= DiagramAstFromGraphCompilerConstants.MinimumEdgeWeight
                || string.Equals(edge.ProvenanceKind, "HumanAssertion", StringComparison.OrdinalIgnoreCase)
                || InventoryConnectionEndpointEdgeClassifier.ShouldIncludeEdgeOnMode(edge, mode))
            .Where(edge => includedNodeIds.Contains(edge.FromNodeId) && includedNodeIds.Contains(edge.ToNodeId))
            .OrderBy(edge => edge.EdgeId, StringComparer.Ordinal)
            .ToList();

        if (isDataFlowMode)
        {
            includedEdges = includedEdges
                .Where(DiagramDataFlowEdgeFilter.IncludeEdge)
                .ToList();
        }
        else if (isDataArchitectureMode)
        {
            includedEdges = includedEdges
                .Where(IsDataArchitectureEdge)
                .ToList();
        }
        else if (mode == DiagramMode.BusinessContinuity)
        {
            includedEdges = includedEdges
                .Where(IsCollectedRecoveryServicesProtectsEdge)
                .ToList();
        }
        else if (options.IncludeRecoveryServices)
        {
            includedEdges = DiagramRecoveryServicesIncluder.IncludeEdges(graph, includedEdges, includedNodeIds);
        }

        IReadOnlyDictionary<string, string> dataFlowStageOverrides = isDataFlowMode
            ? DiagramDataFlowEffectiveStageResolver.BuildStageOverrides(topologyNodes, includedEdges)
            : new Dictionary<string, string>(StringComparer.Ordinal);

        IReadOnlyList<DiagramSubgraph> subgraphs = isDataFlowMode
            ? DiagramDataFlowStageSubgraphPlanner.PlanSubgraphs(topologyNodes, dataFlowStageOverrides)
            : isDataArchitectureMode
                ? DiagramDataArchitectureTypeGroupPlanner.PlanSubgraphs(topologyNodes)
                : subgraphPlanner.PlanSubgraphs(topologyNodes);

        DiagramAst ast = new()
        {
            Title = BuildTitle(mode, options),
            Subgraphs = subgraphs.ToList(),
        };

        int order = 0;
        Dictionary<string, string> nodeIdMap = new(StringComparer.Ordinal);
        HashSet<string> seenTopologyNodeIds = new(StringComparer.Ordinal);

        foreach (GraphNode node in topologyNodes)
        {
            if (!seenTopologyNodeIds.Add(node.NodeId))
            {
                continue;
            }

            string mermaidNodeId = MermaidIdSanitizer.Sanitize(node.NodeId);
            nodeIdMap[node.NodeId] = mermaidNodeId;

            DiagramNode diagramNode = BuildDiagramNode(
                node,
                mermaidNodeId,
                subgraphs,
                mode,
                order++,
                dataFlowStageOverrides);

            if (policyQuestionableNodes.TryGetValue(node.NodeId, out DiagramQuestionableAttention? policyAttention))
            {
                diagramNode.QuestionableAttention = policyAttention;
            }
            else if (options.QuestionableNodes?.TryGetValue(node.NodeId, out DiagramQuestionableAttention? attention) == true)
            {
                diagramNode.QuestionableAttention = attention;
            }

            ast.Nodes.Add(diagramNode);
        }

        foreach (GraphEdge edge in includedEdges)
        {
            if (!nodeIdMap.TryGetValue(edge.FromNodeId, out string? fromId)
                || !nodeIdMap.TryGetValue(edge.ToNodeId, out string? toId))
            {
                continue;
            }

            ast.Edges.Add(new DiagramEdge
            {
                FromNodeId = fromId,
                ToNodeId = toId,
                Label = DiagramEdgeLabelHumanizer.ResolveDisplayLabel(
                    edge.Label,
                    edge.EdgeType,
                    edge.InferenceSource,
                    edge.Properties,
                    diagramMode: mode),
                ProvenanceKind = edge.ProvenanceKind,
                InferenceSource = edge.InferenceSource,
                DeclaredConnectionId = edge.DeclaredConnectionId,
            });
        }

        AddDropGateRows(ast, graph, includedNodeIds, includedEdges, nodeIdMap);

        DiagramAstSubgraphPruner.PruneUnusedSubgraphs(ast);

        if (mode == DiagramMode.Executive)
        {
            DiagramExecutiveRegionPlanner.ApplyRegionSubgraphs(ast, topologyNodes);
            ExecutiveVnetSummaryBuilder.ApplyExecutiveVnetLabels(ast, graph, topologyNodes);
            ExecutiveVnetPeeringEdgeBuilder.Apply(ast, graph, topologyNodes, nodeIdMap);
        }

        DiagramAstExecutiveLayoutSimplifier.FlattenSparseSubgraphs(ast, mode, options);

        if (HidePrivateEndpointCards(mode, options))
        {
            HashSet<string> privateEndpointDiagramNodeIdsToHide = DiagramPrivateEndpointTargetAnnotator.Apply(
                ast,
                graph.Nodes,
                graph.Edges,
                nodeIdMap,
                mode);
            DiagramPrivateEndpointCanvasPruner.RemoveNodes(ast, privateEndpointDiagramNodeIdsToHide);
        }

        if (DiagramNicCollapseApplier.ShouldCollapseNetworkInterfaces(mode))
        {
            DiagramNicCollapseApplier.Apply(ast, graph, nodeIdMap);
        }

        DiagramAstSubgraphPruner.PruneUnusedSubgraphs(ast);

        bool retainNetworkDetailNodes = mode == DiagramMode.ResourceGroup
            || (mode == DiagramMode.FullSubscription && options.IncludeNetworkDetails);

        // Data architecture is a placement canvas: movement hydrators would draw Reads from /
        // Writes to that the mode's honesty caption forbids. Hidden-hop compose still runs so
        // subnet / VNet placement survives mode filters (IDX-02).

        if (isDataArchitectureMode)
        {
            DiagramArmParentChildEdgeHydrator.Apply(ast, graph, nodeIdMap);
            DiagramCollapsedAttachmentEdgeLifter.Apply(ast, graph, nodeIdMap);
        }
        else
        {
            DiagramArmParentChildEdgeHydrator.Apply(ast, graph, nodeIdMap);
            DiagramCollapsedAttachmentEdgeLifter.Apply(ast, graph, nodeIdMap);
            DiagramAstLayoutEdgeBuilder.AddDerivedVmVnetLayoutEdges(ast, graph, mode, nodeIdMap);

            if (mode == DiagramMode.Network)
            {
                DiagramAstSubnetPlacementEdgeEnsurer.Apply(ast, graph, nodeIdMap);
            }

            InventoryDiagramNodeRelationshipApplier.Apply(
                ast,
                graph,
                nodeIdMap,
                mode,
                retainNetworkDetailNodes);
            InventoryDiagramParentAttachmentApplier.Apply(
                ast,
                graph,
                nodeIdMap,
                retainNetworkDetailNodes);
        }

        if (mode == DiagramMode.FullSubscription && !options.IncludeNetworkDetails)
        {
            RemoveFullSubscriptionNetworkDetailNodes(ast, keepPrivateEndpointNodes: options.IncludePrivateEndpointNodes);
        }

        if (!isDataArchitectureMode)
        {
            DiagramStoredHiddenPathShortcutApplier.Apply(ast, graph, nodeIdMap);
            InventoryDiagramIndirectRelationshipApplier.Apply(ast, graph, nodeIdMap, mode);
            InventoryDiagramContainerImageRelationshipApplier.Apply(ast);
            InventoryDiagramNodePoolRelationshipApplier.Apply(ast);
            InventoryDiagramNetworkSecurityPerimeterRelationshipApplier.Apply(ast);
            InventoryDiagramMonitorPrivateLinkScopeRelationshipApplier.Apply(ast);
            InventoryDiagramPrivateAccessRelationshipApplier.Apply(ast, graph, nodeIdMap, retainNetworkDetailNodes);
            InventoryDiagramHiddenPublicIpMarkApplier.Apply(ast, graph, nodeIdMap, retainNetworkDetailNodes);
            InventoryDiagramDefaultRouteRelationshipApplier.Apply(ast, graph, nodeIdMap);
            InventoryDiagramKubernetesServiceLoadBalancerRelationshipApplier.Apply(ast);
            InventoryDiagramFabricCapacityRelationshipApplier.Apply(ast);
            InventoryDiagramStaticSiteRelationshipApplier.Apply(ast);
            InventoryDiagramLoadBalancerBackendRelationshipApplier.Apply(ast, graph, nodeIdMap);
            InventoryDiagramVnetPeeringRelationshipApplier.Apply(ast, graph, nodeIdMap, mode);
            InventoryDiagramExternalTargetApplier.Apply(ast, graph, nodeIdMap, mode);
            InventoryDiagramRoleAccessApplier.Apply(ast, graph, nodeIdMap);
            InventoryDiagramLikelyRelationshipApplier.Apply(ast);
        }
        InventoryDiagramOrphanedStateApplier.Apply(
            ast,
            graph,
            nodeIdMap,
            options.OrphanAnalysisGraph);

        if (isDataFlowMode)
        {
            InventoryDiagramDataFlowTraversalHopApplier.Apply(ast, graph, nodeIdMap, includedEdges);
        }

        DiagramInventoryConnectionRollupApplier.Apply(ast);

        if (!isDataArchitectureMode)
        {
            DiagramAstLayoutEdgeBuilder.EnsureLayoutEdgesWhenEmpty(ast);
        }

        DiagramSparseComponentPacker.Pack(ast);
        InventoryDiagramPrivateEndpointConnectionLabelApplier.Apply(ast, graph, nodeIdMap);
        DiagramPrivateEndpointHiddenTargetVnetPlacementEnsurer.Apply(ast, graph, nodeIdMap, mode);
        DiagramEdgeLabelHumanizer.ApplyToVisibleEdges(ast, mode);
        InventoryDiagramRecoveryServicesRelationshipApplier.Apply(ast, graph, nodeIdMap);

        DiagramEdgeProvenanceDisplayLabelApplier.ApplyToVisibleEdges(ast);
        DiagramConnectionTypeAnnotator.Annotate(ast);

        if (mode == DiagramMode.Executive)
        {
            DiagramExecutiveVnetPeeringOverlayLabelApplier.Apply(ast);
            ExecutiveVnetPeeringEdgeBuilder.EnsureObservedPeeringOnVirtualNetworkPairs(ast);
        }

        if (!isDataArchitectureMode)
        {
            InventoryDiagramDataFlowNsgAnnotationApplier.Apply(ast, graph, nodeIdMap, retainNetworkDetailNodes);
        }

        if (isDataFlowMode)
        {
            ast.FlowchartDirection = "LR";
            ast.CaptionLines = DiagramDataFlowCaptionBuilder.BuildCaptions(topologyNodes, includedEdges).ToList();

            HashSet<string> paintedGraphNodeIds = ast.Nodes
                .Where(node => !string.IsNullOrWhiteSpace(node.SeedNodeId))
                .Select(node => node.SeedNodeId!)
                .ToHashSet(StringComparer.Ordinal);

            InventoryDiagramDataFlowFloorGapCaptionApplier.Apply(ast, graph, paintedGraphNodeIds);
        }
        else if (isDataArchitectureMode)
        {
            ast.CaptionLines =
            [
                DiagramDataArchitectureHonestyLegend.PrimarySentence,
            ];
        }
        else if (mode == DiagramMode.BusinessContinuity)
        {
            ast.CaptionLines = options.RecoveryServicesCollectionIncomplete
                ?
                [
                    "Protection coverage is incomplete. A vault with no line may still protect resources this snapshot could not read.",
                ]
                :
                [
                    "Lines are backup or replication items collected from the vault. Resources with no line have no collected protection item in this snapshot.",
                ];
        }
        else if (mode == DiagramMode.Executive && executiveSparseResourceFallback)
        {
            ast.CaptionLines =
            [
                "This view shows the first 12 resources drawn on this diagram from the collected snapshot. It is not a sponsor summary.",
            ];
        }
        else if (mode == DiagramMode.Executive)
        {
            string? singleRegionCaption = DiagramExecutiveRegionPlanner.BuildSingleRegionCaption(topologyNodes, ast.Nodes);

            if (!string.IsNullOrWhiteSpace(singleRegionCaption))
            {
                ast.CaptionLines = [singleRegionCaption];
            }
            else if (ast.CaptionLines.Count == 0)
            {
                ast.CaptionLines = [DiagramExecutiveRegionPlanner.DefaultExecutiveInventoryCaption];
            }
        }

        InventoryDiagramUnrecognizedResourceProjection.Apply(ast, graph);

        return ast;
    }

    private static List<GraphNode> ExpandBusinessContinuityNodes(GraphSnapshot graph, List<GraphNode> vaultNodes)
    {
        HashSet<string> includedNodeIds = vaultNodes
            .Select(node => node.NodeId)
            .ToHashSet(StringComparer.Ordinal);

        Dictionary<string, GraphNode> nodesById = IndexNodesById(graph.Nodes);

        List<GraphNode> expanded = vaultNodes.ToList();

        foreach (GraphEdge edge in graph.Edges)
        {
            if (!IsCollectedRecoveryServicesProtectsEdge(edge))
            {
                continue;
            }

            if (!includedNodeIds.Contains(edge.FromNodeId))
            {
                continue;
            }

            if (!nodesById.TryGetValue(edge.ToNodeId, out GraphNode? targetNode))
            {
                continue;
            }

            if (includedNodeIds.Add(targetNode.NodeId))
            {
                expanded.Add(targetNode);
            }
        }

        return expanded
            .OrderBy(node => DiagramAstGraphNodeClassifier.ReadArmId(node), StringComparer.Ordinal)
            .ToList();
    }

    private static bool IsCollectedRecoveryServicesProtectsEdge(GraphEdge edge)
    {
        if (!string.Equals(edge.EdgeType, GraphEdgeTypes.Protects, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        string? inferenceSource = edge.InferenceSource;

        return !string.IsNullOrWhiteSpace(inferenceSource)
            && (inferenceSource.Equals(GraphEdgeInferenceSources.InventoryRecoveryServicesProtects, StringComparison.OrdinalIgnoreCase)
                || inferenceSource.Equals(GraphEdgeInferenceSources.InventoryRecoveryServicesReplicates, StringComparison.OrdinalIgnoreCase));
    }

    private DiagramNode BuildDiagramNode(
        GraphNode node,
        string mermaidNodeId,
        IReadOnlyList<DiagramSubgraph> subgraphs,
        DiagramMode mode,
        int orderKey,
        IReadOnlyDictionary<string, string> dataFlowStageOverrides)
    {
        // Rollup nodes ("+N more databases") are not real resources: no seed, so the outline
        // does not offer Focus neighborhood on them, and no ARM metadata to humanize.
        bool isOverflow = DiagramExecutiveAlwaysShowSelector.IsOverflowNode(node);

        string? subgraphId = mode switch
        {
            DiagramMode.DataFlow => DiagramDataFlowStageSubgraphPlanner.ResolveSubgraphId(
                node,
                subgraphs,
                dataFlowStageOverrides),
            DiagramMode.DataArchitecture => DiagramDataArchitectureTypeGroupPlanner.ResolveSubgraphId(node, subgraphs),
            _ => subgraphPlanner.ResolveSubgraphId(node, subgraphs),
        };

        return new DiagramNode
        {
            NodeId = mermaidNodeId,
            Label = node.Label,
            NodeType = node.NodeType,
            SubgraphId = subgraphId,
            OrderKey = orderKey,
            CloudResourceId = isOverflow ? null : DiagramAstGraphNodeClassifier.ReadCloudResourceId(node),
            ArmResourceId = isOverflow || !DiagramAstGraphNodeClassifier.TryReadStoredArmId(node, out string? storedArmId)
                ? null
                : storedArmId,
            SeedNodeId = isOverflow ? null : node.NodeId,
            ArmResourceType = isOverflow || !DiagramAstGraphNodeClassifier.TryReadStoredArmType(node, out string? storedArmType)
                ? null
                : storedArmType,
            ArmResourceKind = isOverflow ? null : DiagramAstGraphNodeClassifier.ReadKind(node),
            ExternalLinkedServiceType = isOverflow
                ? null
                : node.Properties.TryGetValue(
                    AzureInventoryAdfExternalSourceNodeFactory.ExternalLinkedServiceTypePropertyKey,
                    out string? linkedServiceType)
                    ? linkedServiceType
                    : null,
            ExternalFactoryName = isOverflow
                ? null
                : ReadNodeProperty(
                    node,
                    AzureInventoryAdfExternalSourceNodeFactory.ExternalFactoryNamePropertyKey),
            ExternalFactoryNames = isOverflow
                ? []
                : ReadExternalFactoryNames(node),
            ExternalTargetHost = isOverflow
                ? null
                : ReadNodeProperty(
                    node,
                    AzureInventoryAdfExternalSourceNodeFactory.ExternalTargetHostPropertyKey),
            ExternalIntegrationRuntime = isOverflow
                ? null
                : ReadNodeProperty(
                    node,
                    AzureInventoryAdfExternalSourceNodeFactory.ExternalIntegrationRuntimePropertyKey),
            ExternalHostInKeyVault = !isOverflow
                && string.Equals(
                    ReadNodeProperty(
                        node,
                        AzureInventoryAdfExternalSourceNodeFactory.ExternalHostInKeyVaultPropertyKey),
                    "true",
                    StringComparison.OrdinalIgnoreCase),
            ArmResourceGroup = isOverflow ? null : DiagramAstGraphNodeClassifier.ReadResourceGroup(node),
            IsExecutiveOverflow = isOverflow,
        };
    }

    private static string? ReadNodeProperty(GraphNode node, string propertyKey)
    {
        return node.Properties.TryGetValue(propertyKey, out string? value)
            && !string.IsNullOrWhiteSpace(value)
            ? value
            : null;
    }

    private static List<string> ReadExternalFactoryNames(GraphNode node)
    {
        if (!node.Properties.TryGetValue(
                AzureInventoryAdfExternalSourceNodeFactory.ExternalFactoryNamesPropertyKey,
                out string? raw)
            || string.IsNullOrWhiteSpace(raw))
        {
            return [];
        }

        return raw
            .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(name => name.Length > 0)
            .ToList();
    }

    private static void AddDropGateRows(
        DiagramAst ast,
        GraphSnapshot graph,
        IReadOnlySet<string> includedNodeIds,
        IReadOnlyList<GraphEdge> includedEdges,
        IReadOnlyDictionary<string, string> graphToDiagramNodeId)
    {
        HashSet<string> includedEdgeIds = includedEdges
            .Select(edge => edge.EdgeId)
            .ToHashSet(StringComparer.Ordinal);
        Dictionary<string, GraphNode> graphNodesById = graph.Nodes
            .GroupBy(node => node.NodeId, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.First(), StringComparer.Ordinal);

        foreach (GraphEdge edge in graph.Edges)
        {
            if (includedEdgeIds.Contains(edge.EdgeId)
                || !graphToDiagramNodeId.TryGetValue(edge.FromNodeId, out string? fromNodeId)
                || !graphToDiagramNodeId.TryGetValue(edge.ToNodeId, out string? toNodeId))
            {
                continue;
            }

            string reason = edge.Weight < DiagramAstFromGraphCompilerConstants.MinimumEdgeWeight
                ? "below-minimum-weight"
                : !includedNodeIds.Contains(edge.FromNodeId) || !includedNodeIds.Contains(edge.ToNodeId)
                    ? ResolveHiddenEndpointDropReason(edge, graphNodesById)
                    : "mode-filter";

            ast.DropGateRows.Add(new DiagramDropGateRow
            {
                FromNodeId = fromNodeId,
                ToNodeId = toNodeId,
                Reason = reason,
            });
        }
    }

    private static string ResolveHiddenEndpointDropReason(
        GraphEdge edge,
        IReadOnlyDictionary<string, GraphNode> graphNodesById)
    {
        if ((graphNodesById.TryGetValue(edge.FromNodeId, out GraphNode? fromNode)
                && DiagramAstGraphNodeClassifier.ReadArmType(fromNode).Contains("/subnets", StringComparison.OrdinalIgnoreCase))
            || (graphNodesById.TryGetValue(edge.ToNodeId, out GraphNode? toNode)
                && DiagramAstGraphNodeClassifier.ReadArmType(toNode).Contains("/subnets", StringComparison.OrdinalIgnoreCase)))
        {
            return "endpoint-peeled-or-hidden";
        }

        if (string.Equals(
                edge.InferenceSource,
                GraphEdgeInferenceSources.InventoryResourceGroupCollocation,
                StringComparison.OrdinalIgnoreCase))
        {
            return "collocation";
        }

        return "mode-filter";
    }

    private static string BuildTitle(DiagramMode mode, DiagramAstCompileOptions options)
    {
        if (mode == DiagramMode.ResourceGroup)
        {
            if (string.IsNullOrWhiteSpace(options.ResourceGroupName))
            {
                return $"Azure inventory ({mode}) — Resource group name was not stored.";
            }

            return $"Azure inventory ({mode}) — {options.ResourceGroupName}";
        }

        if (mode == DiagramMode.FullSubscription && options.CollapseToResourceGroupMap)
        {
            return $"Azure inventory ({mode}) — {DiagramAstFromGraphCompilerConstants.ResourceGroupMapTitleSuffix}";
        }

        if (mode == DiagramMode.FullSubscription && options.CollapseToBackboneKeep)
        {
            return $"Azure inventory ({mode}) — {DiagramAstFromGraphCompilerConstants.BackboneKeepTitleSuffix}";
        }

        return $"Azure inventory ({mode})";
    }

    private static List<GraphNode> ApplyModeNodeFilter(
        GraphSnapshot graph,
        List<GraphNode> nodes,
        DiagramMode mode,
        DiagramAstCompileOptions options,
        ref bool executiveSparseResourceFallback)
    {
        switch (mode)
        {
            case DiagramMode.Executive:
                ExecutiveFilterResult executiveFilter = ApplyExecutiveFilter(nodes, options);
                executiveSparseResourceFallback = executiveFilter.UsedSparseResourceFallback;

                return ApplyNetworkInterfaceCollapse(
                    graph,
                    mode,
                    NetworkDiagramNodeFilter.ExcludeNetworkInterfaces(executiveFilter.Nodes));
            case DiagramMode.Architecture:
                return ApplyNetworkInterfaceCollapse(
                    graph,
                    mode,
                    NetworkDiagramNodeFilter.ExcludeNetworkInterfaces(
                        FilterByCategories(
                            nodes,
                            GraphTopologyCategories.Compute,
                            GraphTopologyCategories.Network,
                            GraphTopologyCategories.Storage)));
            case DiagramMode.Network:
                return ApplyNetworkInterfaceCollapse(
                    graph,
                    mode,
                    NetworkDiagramPlacementWorkloadIncluder.Include(
                        graph,
                        DiagramNicCollapseApplier.IncludeVirtualMachinesAttachedToNetworkInterfaces(
                            graph,
                            IncludeInventoryConnectedVirtualMachines(
                                graph,
                                NetworkDiagramNodeFilter.ExcludeNetworkInterfaces(
                                    FilterByCategories(nodes, GraphTopologyCategories.Network))))));
            case DiagramMode.Security:
                return ApplyNetworkInterfaceCollapse(
                    graph,
                    mode,
                    NetworkDiagramNodeFilter.ExcludeNetworkInterfaces(FilterSecurityNodes(nodes)));
            case DiagramMode.BusinessContinuity:
                return nodes
                    .Where(node => string.Equals(
                        DiagramAstGraphNodeClassifier.ReadArmType(node),
                        "Microsoft.RecoveryServices/vaults",
                        StringComparison.OrdinalIgnoreCase))
                    .ToList();
            case DiagramMode.Identity:
                return FilterByCategories(nodes, GraphTopologyCategories.Identity);
            case DiagramMode.Data:
                return ExcludeExternalSourceNodes(
                    FilterByCategories(nodes, GraphTopologyCategories.Data, GraphTopologyCategories.Storage));
            case DiagramMode.DataFlow:
                return ApplyDataFlowFilter(nodes);
            case DiagramMode.DataArchitecture:
                return ApplyDataArchitectureFilter(nodes);
            case DiagramMode.FullSubscription:
                return ApplyFullSubscriptionNodeFilter(nodes);
            case DiagramMode.ResourceGroup:
                return FilterByResourceGroup(graph, nodes, options.ResourceGroupName);
            case DiagramMode.SelectedResources:
                return FilterBySelectedNodes(graph, nodes, options.SelectedNodeIds);
            case DiagramMode.DependencyNeighborhood:
                return FilterByNeighborhood(graph, nodes, options);
            case DiagramMode.Avd:
                return NetworkDiagramNodeFilter.ExcludeNetworkInterfaces(nodes);
            default:
                throw new ArgumentOutOfRangeException(nameof(mode), mode, "Unsupported diagram mode.");
        }
    }

    private static void RemoveFullSubscriptionNetworkDetailNodes(DiagramAst ast, bool keepPrivateEndpointNodes)
    {
        HashSet<string> hiddenNodeIds = ast.Nodes
            .Where(node => IsFullSubscriptionNetworkDetailNode(node.ArmResourceType, keepPrivateEndpointNodes))
            .Select(node => node.NodeId)
            .ToHashSet(StringComparer.Ordinal);

        if (hiddenNodeIds.Count == 0)
        {
            return;
        }

        ast.Nodes.RemoveAll(node => hiddenNodeIds.Contains(node.NodeId));
        ast.Edges.RemoveAll(edge =>
            hiddenNodeIds.Contains(edge.FromNodeId) || hiddenNodeIds.Contains(edge.ToNodeId));
    }

    private static bool IsFullSubscriptionNetworkDetailNode(string? armType, bool keepPrivateEndpointNodes)
    {
        if (string.IsNullOrWhiteSpace(armType))
        {
            return false;
        }

        if (armType.Contains("publicIPAddresses", StringComparison.OrdinalIgnoreCase)
            || armType.Contains("networkSecurityGroups", StringComparison.OrdinalIgnoreCase)
            || armType.Contains("routeTables", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (keepPrivateEndpointNodes)
        {
            return false;
        }

        return armType.Contains("privateEndpoints", StringComparison.OrdinalIgnoreCase)
            && !armType.Contains("managedPrivateEndpoints", StringComparison.OrdinalIgnoreCase);
    }

    private static bool HidePrivateEndpointCards(DiagramMode mode, DiagramAstCompileOptions options)
    {
        if (mode == DiagramMode.FullSubscription && options.IncludeNetworkDetails)
        {
            return false;
        }

        return !options.IncludePrivateEndpointNodes;
    }

    private static List<GraphNode> ApplyFullSubscriptionNodeFilter(List<GraphNode> nodes)
    {
        // Keep subnets so derived VM→subnet edges (via NIC hops) have a visible landing node.
        return NetworkDiagramNodeFilter.ExcludeNetworkInterfaces(
            ExcludeCollapsedAccessConnectors(
                ExcludeExternalSourceNodes(nodes)));
    }

    private static List<GraphNode> ApplyNetworkInterfaceCollapse(
        GraphSnapshot graph,
        DiagramMode mode,
        List<GraphNode> nodes)
    {
        if (!DiagramNicCollapseApplier.ShouldCollapseNetworkInterfaces(mode))
        {
            return nodes;
        }

        return DiagramNicCollapseApplier.IncludePublicIpsExposingVisibleOwners(graph, nodes);
    }

    /// <summary>
    /// Executive = all VNet / subscription / RG summary nodes followed by the always-show tiers (IDL-06).
    /// Tier order is preserved so the flat grid reads workloads → databases → storage → data factories.
    /// </summary>
    private sealed record ExecutiveFilterResult(List<GraphNode> Nodes, bool UsedSparseResourceFallback);

    private static ExecutiveFilterResult ApplyExecutiveFilter(List<GraphNode> nodes, DiagramAstCompileOptions options)
    {
        List<GraphNode> summaryNodes = nodes
            .Where(DiagramAstGraphNodeClassifier.IsExecutiveSummaryNode)
            .ToList();

        List<GraphNode> alwaysShowNodes = DiagramExecutiveAlwaysShowSelector.Select(nodes, options.HiddenExecutiveTierKeys);

        if (summaryNodes.Count == 0 && alwaysShowNodes.Count == 0)
        {
            // Snapshot has neither VNets nor tiered resources — show something rather than an empty canvas.
            return new ExecutiveFilterResult(
                nodes
                    .Take(DiagramAstFromGraphCompilerConstants.ExecutiveMaxResourceNodes)
                    .ToList(),
                true);
        }

        return new ExecutiveFilterResult(
            summaryNodes
                .Concat(alwaysShowNodes)
                .ToList(),
            false);
    }

    private static List<GraphNode> IncludeInventoryConnectedVirtualMachines(
        GraphSnapshot graph,
        List<GraphNode> nodes)
    {
        HashSet<string> includedNodeIds = nodes
            .Select(node => node.NodeId)
            .ToHashSet(StringComparer.Ordinal);

        Dictionary<string, GraphNode> nodesById = IndexNodesById(graph.Nodes);

        foreach (GraphEdge edge in graph.Edges)
        {
            if (edge.Weight < DiagramAstFromGraphCompilerConstants.MinimumEdgeWeight)
            {
                continue;
            }

            if (!edge.EdgeType.Equals(GraphEdgeTypes.ConnectsTo, StringComparison.Ordinal))
            {
                continue;
            }

            if (!nodesById.TryGetValue(edge.FromNodeId, out GraphNode? fromNode)
                || !nodesById.TryGetValue(edge.ToNodeId, out GraphNode? toNode))
            {
                continue;
            }

            if (includedNodeIds.Contains(edge.FromNodeId) && IsVirtualMachineNode(toNode))
            {
                nodes.Add(toNode);
                includedNodeIds.Add(toNode.NodeId);
            }

            if (includedNodeIds.Contains(edge.ToNodeId) && IsVirtualMachineNode(fromNode))
            {
                nodes.Add(fromNode);
                includedNodeIds.Add(fromNode.NodeId);
            }
        }

        return nodes
            .OrderBy(DiagramAstGraphNodeClassifier.ReadArmId, StringComparer.Ordinal)
            .ToList();
    }

    private static bool IsVirtualMachineNode(GraphNode node)
    {
        return DiagramAstGraphNodeClassifier.ReadArmType(node)
            .Contains("virtualMachines", StringComparison.OrdinalIgnoreCase);
    }

    private static List<GraphNode> FilterByCategories(List<GraphNode> nodes, params string[] categories)
    {
        HashSet<string> allowed = categories.ToHashSet(StringComparer.OrdinalIgnoreCase);

        return nodes
            .Where(node => allowed.Contains(DiagramAstGraphNodeClassifier.ResolveCategory(node)))
            .ToList();
    }

    private static List<GraphNode> FilterSecurityNodes(List<GraphNode> nodes)
    {
        return nodes
            .Where(node =>
            {
                string armType = DiagramAstGraphNodeClassifier.ReadArmType(node);

                return armType.Contains("networksecuritygroups", StringComparison.OrdinalIgnoreCase)
                    || armType.Contains("firewalls", StringComparison.OrdinalIgnoreCase)
                    || armType.Contains("frontdoors", StringComparison.OrdinalIgnoreCase)
                    || armType.Contains("applicationgateways", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(
                        DiagramAstGraphNodeClassifier.ResolveCategory(node),
                        GraphTopologyCategories.Network,
                        StringComparison.Ordinal);
            })
            .ToList();
    }

    private static List<GraphNode> FilterByResourceGroup(
        GraphSnapshot graph,
        List<GraphNode> nodes,
        string? resourceGroupName)
    {
        if (string.IsNullOrWhiteSpace(resourceGroupName))
        {
            return [];
        }

        HashSet<string> selectedIds = nodes
            .Where(node => string.Equals(
                DiagramAstGraphNodeClassifier.ReadResourceGroup(node),
                resourceGroupName,
                StringComparison.OrdinalIgnoreCase))
            .Select(node => node.NodeId)
            .ToHashSet(StringComparer.Ordinal);

        AddCitedAttachmentEndpoints(graph, selectedIds);

        return nodes.Where(node => selectedIds.Contains(node.NodeId)).ToList();
    }

    private static List<GraphNode> FilterBySelectedNodes(
        GraphSnapshot graph,
        List<GraphNode> nodes,
        IReadOnlyList<string>? selectedNodeIds)
    {
        if (selectedNodeIds is null || selectedNodeIds.Count == 0)
        {
            return [];
        }

        HashSet<string> selected = selectedNodeIds.ToHashSet(StringComparer.Ordinal);

        AddCitedAttachmentEndpoints(graph, selected);

        return nodes.Where(node => selected.Contains(node.NodeId)).ToList();
    }

    private static void AddCitedAttachmentEndpoints(GraphSnapshot graph, HashSet<string> selectedIds)
    {
        foreach (GraphEdge edge in graph.Edges)
        {
            if (edge.Weight < DiagramAstFromGraphCompilerConstants.MinimumEdgeWeight)
            {
                continue;
            }

            if (!InventoryDiagramIndirectRelationshipResolver.IsCitedEdge(edge))
            {
                continue;
            }

            if (selectedIds.Contains(edge.FromNodeId))
            {
                selectedIds.Add(edge.ToNodeId);
            }

            if (selectedIds.Contains(edge.ToNodeId))
            {
                selectedIds.Add(edge.FromNodeId);
            }
        }
    }

    private static List<GraphNode> FilterByNeighborhood(
        GraphSnapshot graph,
        List<GraphNode> nodes,
        DiagramAstCompileOptions options)
    {
        string? resolvedSeedNodeId = DiagramNeighborhoodSeedResolver.TryResolveGraphNodeId(
            nodes,
            options.NeighborhoodSeedNodeId);

        if (string.IsNullOrWhiteSpace(resolvedSeedNodeId))
        {
            return [];
        }

        HashSet<string> nodeIds = nodes.Select(node => node.NodeId).ToHashSet(StringComparer.Ordinal);
        Dictionary<string, HashSet<string>> adjacency =
            DiagramHopFocusGraphAdjacencyBuilder.Build(graph, nodeIds);
        HashSet<string> visited = DiagramHopFocusGraphAdjacencyBuilder.CollectReachable(
            adjacency,
            resolvedSeedNodeId,
            options.NeighborhoodDepth);

        return nodes
            .Where(node => visited.Contains(node.NodeId))
            .Where(node => !DiagramHopFocusGraphAdjacencyBuilder.IsHiddenTransitNode(node))
            .ToList();
    }


    private static List<GraphNode> ApplyDataFlowFilter(List<GraphNode> nodes)
    {
        return nodes
            .Where(node => InventoryDataFlowStageResolver.Resolve(node) is not null)
            .ToList();
    }

    private static List<GraphNode> ApplyDataArchitectureFilter(List<GraphNode> nodes)
    {
        return nodes
            .Where(InventoryDataFlowStageResolver.IsDataArchitectureNode)
            .ToList();
    }

    private static List<GraphNode> ExcludeCollapsedAccessConnectors(List<GraphNode> nodes)
    {
        return nodes
            .Where(node => !node.Properties.TryGetValue(
                    AzureInventoryDatabricksAccessConnector.CollapseNodePropertyKey,
                    out string? collapsed)
                || !string.Equals(collapsed, "true", StringComparison.OrdinalIgnoreCase))
            .ToList();
    }

    private static List<GraphNode> ExcludeExternalSourceNodes(List<GraphNode> nodes)
    {
        return nodes
            .Where(node => !DiagramAstGraphNodeClassifier.IsExternalSourceNode(node))
            .ToList();
    }

    private static bool IsDataArchitectureEdge(GraphEdge edge)
    {
        ArgumentNullException.ThrowIfNull(edge);

        return string.Equals(edge.EdgeType, GraphEdgeTypes.Contains, StringComparison.OrdinalIgnoreCase)
            || string.Equals(edge.EdgeType, GraphEdgeTypes.ContainsResource, StringComparison.OrdinalIgnoreCase);
    }

    private static Dictionary<string, GraphNode> IndexNodesById(IEnumerable<GraphNode> nodes)
    {
        return nodes
            .GroupBy(node => node.NodeId, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.First(), StringComparer.Ordinal);
    }
}

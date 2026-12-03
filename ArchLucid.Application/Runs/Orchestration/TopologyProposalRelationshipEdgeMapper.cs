using ArchLucid.Application.Analysis;
using ArchLucid.Contracts.Agents;
using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Manifest;
using ArchLucid.KnowledgeGraph;
using ArchLucid.KnowledgeGraph.Models;

namespace ArchLucid.Application.Runs.Orchestration;

/// <summary>
///     Maps topology agent <see cref="ManifestRelationship" /> proposals onto typed graph edges.
/// </summary>
public static class TopologyProposalRelationshipEdgeMapper
{
    public static IReadOnlyList<GraphEdge> MapRelationships(
        IReadOnlyList<GraphNode> topologyNodes,
        IReadOnlyList<ManifestRelationship> relationships,
        IReadOnlyDictionary<string, string>? endpointAliases = null)
    {
        ArgumentNullException.ThrowIfNull(topologyNodes);
        ArgumentNullException.ThrowIfNull(relationships);

        if (relationships.Count == 0)
            return [];

        HashSet<string> unindexedTerraformEndpointIdentities = [];
        HashSet<string> indexedTerraformEndpointIdentities = [];
        // A root address may resolve to an indexed node only when that root has one inventoried instance.
        Dictionary<string, string> uniqueIndexedTerraformEndpointNodeIds = new(StringComparer.OrdinalIgnoreCase);
        HashSet<string> ambiguousIndexedTerraformEndpointIdentities = [];
        Dictionary<string, List<string>> ambiguousIndexedTerraformEndpointNodeIds = new(StringComparer.OrdinalIgnoreCase);
        // Two child modules often declare the same resource label. The shared leaf must fan out
        // the way an unindexed count root does, instead of sticking to the first module indexed.
        Dictionary<string, List<string>> ambiguousSharedTerraformLeafNodeIds = new(StringComparer.OrdinalIgnoreCase);
        Dictionary<string, string> endpointKeyToNodeId = BuildEndpointResolutionIndex(
            topologyNodes,
            endpointAliases,
            unindexedTerraformEndpointIdentities,
            indexedTerraformEndpointIdentities,
            uniqueIndexedTerraformEndpointNodeIds,
            ambiguousIndexedTerraformEndpointIdentities,
            ambiguousIndexedTerraformEndpointNodeIds,
            ambiguousSharedTerraformLeafNodeIds);

        List<GraphEdge> edges = [];

        foreach (ManifestRelationship relationship in relationships)
        {
            List<string> fromNodeIds = ResolveEndpointNodeIds(
                relationship.SourceId,
                topologyNodes,
                endpointKeyToNodeId,
                unindexedTerraformEndpointIdentities,
                indexedTerraformEndpointIdentities,
                ambiguousIndexedTerraformEndpointIdentities,
                ambiguousIndexedTerraformEndpointNodeIds,
                ambiguousSharedTerraformLeafNodeIds);

            if (fromNodeIds.Count == 0)
                continue;

            List<string> toNodeIds = ResolveEndpointNodeIds(
                relationship.TargetId,
                topologyNodes,
                endpointKeyToNodeId,
                unindexedTerraformEndpointIdentities,
                indexedTerraformEndpointIdentities,
                ambiguousIndexedTerraformEndpointIdentities,
                ambiguousIndexedTerraformEndpointNodeIds,
                ambiguousSharedTerraformLeafNodeIds);

            if (toNodeIds.Count == 0)
                continue;

            string edgeType = MapRelationshipType(relationship.RelationshipType);

            foreach (string fromNodeId in fromNodeIds)
            {
                foreach (string toNodeId in toNodeIds)
                {
                    edges.Add(new GraphEdge
                    {
                        EdgeId = $"agent-rel-{fromNodeId}-{toNodeId}-{edgeType}",
                        FromNodeId = fromNodeId,
                        ToNodeId = toNodeId,
                        EdgeType = edgeType,
                        Label = relationship.RelationshipType.ToString(),
                        Weight = 1d,
                        InferenceSource = GraphEdgeInferenceSources.AgentProposalRelationship
                    });
                }
            }
        }

        return edges;
    }

    private static Dictionary<string, string> BuildEndpointResolutionIndex(
        IReadOnlyList<GraphNode> topologyNodes,
        IReadOnlyDictionary<string, string>? endpointAliases,
        HashSet<string> unindexedTerraformEndpointIdentities,
        HashSet<string> indexedTerraformEndpointIdentities,
        Dictionary<string, string> uniqueIndexedTerraformEndpointNodeIds,
        HashSet<string> ambiguousIndexedTerraformEndpointIdentities,
        Dictionary<string, List<string>> ambiguousIndexedTerraformEndpointNodeIds,
        Dictionary<string, List<string>> ambiguousSharedTerraformLeafNodeIds)
    {
        Dictionary<string, string> endpointKeyToNodeId = new(StringComparer.OrdinalIgnoreCase);
        Dictionary<string, List<string>> sharedLeafNodeIds = new(StringComparer.OrdinalIgnoreCase);
        // An indexed data source leaf is azurerm_<type>.<name>, which the managed resource already owns.
        // The data.<type>.<name> root has to be recorded separately or it resolves to that managed node.
        Dictionary<string, string> uniqueIndexedDataSourceRootNodeIds = new(StringComparer.OrdinalIgnoreCase);
        Dictionary<string, List<string>> ambiguousIndexedDataSourceRootNodeIds = new(StringComparer.OrdinalIgnoreCase);

        foreach (GraphNode node in topologyNodes)
        {
            if (!string.Equals(node.NodeType, GraphNodeTypes.TopologyResource, StringComparison.OrdinalIgnoreCase))
                continue;

            TopologyProposalRelationshipEndpointIndex.AddGraphNodeResolutionKeys(endpointKeyToNodeId, node);

            string canonicalSourceId =
                TopologyProposalRelationshipEndpointIndex.CanonicalizeTerraformEndpointReferenceForLookup(
                    node.SourceId ?? string.Empty);

            string? terraformEndpointIdentity =
                TopologyProposalTerraformSourceIdHeuristics.TryNormalizeTerraformEndpointIdentity(canonicalSourceId);

            if (terraformEndpointIdentity is null)
                continue;

            bool dataSourceAddress = IsTerraformDataSourceAddress(canonicalSourceId);

            if (dataSourceAddress
                && !string.IsNullOrWhiteSpace(node.NodeId)
                && endpointKeyToNodeId.TryGetValue(terraformEndpointIdentity, out string? leafOwner)
                && string.Equals(leafOwner, node.NodeId, StringComparison.Ordinal)
                && !string.Equals(canonicalSourceId, terraformEndpointIdentity, StringComparison.OrdinalIgnoreCase))
            {
                // A data source leaf is azurerm_<type>.<name> after the data mode segment is dropped.
                // That key is the managed resource address and must stay available for the managed node.
                endpointKeyToNodeId.Remove(terraformEndpointIdentity);
            }

            string sharedLeafKey = dataSourceAddress
                ? "data." + terraformEndpointIdentity
                : terraformEndpointIdentity;

            if (!string.IsNullOrWhiteSpace(node.NodeId))
            {
                if (!sharedLeafNodeIds.TryGetValue(sharedLeafKey, out List<string>? leafNodes))
                {
                    leafNodes = [];
                    sharedLeafNodeIds[sharedLeafKey] = leafNodes;
                }

                if (!leafNodes.Contains(node.NodeId))
                    leafNodes.Add(node.NodeId);
            }

            string? withoutInstanceKey =
                TerraformAzurermResourceTypeParser.TryStripTrailingInstanceKey(terraformEndpointIdentity);

            if (withoutInstanceKey is null)
                unindexedTerraformEndpointIdentities.Add(terraformEndpointIdentity);
            else
            {
                indexedTerraformEndpointIdentities.Add(withoutInstanceKey);

                if (dataSourceAddress && !string.IsNullOrWhiteSpace(node.NodeId))
                    RememberIndexedDataSourceRoot(
                        "data." + withoutInstanceKey,
                        node.NodeId,
                        uniqueIndexedDataSourceRootNodeIds,
                        ambiguousIndexedDataSourceRootNodeIds);

                if (ambiguousIndexedTerraformEndpointIdentities.Contains(withoutInstanceKey))
                {
                    ambiguousIndexedTerraformEndpointNodeIds[withoutInstanceKey].Add(node.NodeId);
                    continue;
                }

                if (!uniqueIndexedTerraformEndpointNodeIds.TryAdd(withoutInstanceKey, node.NodeId))
                {
                    string firstNodeId = uniqueIndexedTerraformEndpointNodeIds[withoutInstanceKey];
                    uniqueIndexedTerraformEndpointNodeIds.Remove(withoutInstanceKey);
                    ambiguousIndexedTerraformEndpointIdentities.Add(withoutInstanceKey);
                    ambiguousIndexedTerraformEndpointNodeIds[withoutInstanceKey] = [firstNodeId, node.NodeId];
                }
            }
        }

        foreach (KeyValuePair<string, List<string>> sharedLeaf in sharedLeafNodeIds)
        {
            if (sharedLeaf.Value.Count < 2)
                continue;

            ambiguousSharedTerraformLeafNodeIds[sharedLeaf.Key] = sharedLeaf.Value;
        }

        foreach (KeyValuePair<string, string> uniqueIndexedEndpoint in uniqueIndexedTerraformEndpointNodeIds)
        {
            if (unindexedTerraformEndpointIdentities.Contains(uniqueIndexedEndpoint.Key)
                || ambiguousIndexedTerraformEndpointIdentities.Contains(uniqueIndexedEndpoint.Key))
                continue;

            endpointKeyToNodeId.TryAdd(uniqueIndexedEndpoint.Key, uniqueIndexedEndpoint.Value);
        }

        foreach (GraphNode node in topologyNodes)
        {
            if (!string.Equals(node.NodeType, GraphNodeTypes.TopologyResource, StringComparison.OrdinalIgnoreCase))
                continue;

            TopologyProposalTerraformSourceIdHeuristics.AddGraphNodeTerraformSyntheticLabelResolutionFallback(
                endpointKeyToNodeId,
                node.Label,
                node.Category,
                node.SourceId,
                node.NodeId);
        }

        foreach (GraphNode node in topologyNodes)
        {
            if (!string.Equals(node.NodeType, GraphNodeTypes.TopologyResource, StringComparison.OrdinalIgnoreCase))
                continue;

            TopologyProposalTerraformSourceIdHeuristics.PreferCategorizedSyntheticAlias(
                endpointKeyToNodeId,
                node.Label,
                node.Category,
                node.NodeId);
        }

        if (endpointAliases is not null)
        {
            foreach (KeyValuePair<string, string> alias in endpointAliases)
            {
                if (string.IsNullOrWhiteSpace(alias.Key) || string.IsNullOrWhiteSpace(alias.Value))
                    continue;

                string trimmedKey = alias.Key.Trim();
                string resolvedNodeId = NormalizeAliasTargetNodeId(alias.Value);

                bool aliasTargetResolves = TryResolveNodeId(
                    resolvedNodeId,
                    endpointKeyToNodeId,
                    unindexedTerraformEndpointIdentities,
                    indexedTerraformEndpointIdentities,
                    out string canonicalNodeId);

                if (aliasTargetResolves)
                    resolvedNodeId = canonicalNodeId;

                if (GraphAzureInventoryReconciliationAnalyzer.LooksLikeArmResourceId(trimmedKey))
                {
                    TopologyProposalEndpointArmKeys.AddArmResourceIdResolutionAliases(
                        endpointKeyToNodeId,
                        trimmedKey,
                        resolvedNodeId);
                }
                else
                {
                    // Declared aliases override inferred labels, but cannot remap a real topology node ID.

                    if (!topologyNodes.Any(node =>
                            string.Equals(node.NodeId, trimmedKey, StringComparison.OrdinalIgnoreCase)))
                    {
                        RegisterDeclaredEndpointAliasMapping(
                            endpointKeyToNodeId,
                            trimmedKey,
                            resolvedNodeId,
                            aliasTargetResolves);
                    }

                    string canonicalTerraformKey =
                        TopologyProposalRelationshipEndpointIndex.CanonicalizeTerraformEndpointReferenceForLookup(trimmedKey);

                    if (!string.Equals(canonicalTerraformKey, trimmedKey, StringComparison.OrdinalIgnoreCase))
                    {
                        RegisterDeclaredEndpointAliasMapping(
                            endpointKeyToNodeId,
                            canonicalTerraformKey,
                            resolvedNodeId,
                            aliasTargetResolves);
                    }
                }

                string? normalizedSyntheticKey =
                    TopologyProposalRelationshipEndpointIndex.NormalizeSyntheticEndpointReference(trimmedKey);

                if (normalizedSyntheticKey is not null)
                {
                    RegisterDeclaredEndpointAliasMapping(
                        endpointKeyToNodeId,
                        normalizedSyntheticKey,
                        resolvedNodeId,
                        aliasTargetResolves);
                }
            }
        }

        // The shared leaf stays in the ambiguous fan-out map. Leaving it as a unique key
        // made a different module prefix resolve to whichever module was indexed first.

        foreach (string sharedLeaf in ambiguousSharedTerraformLeafNodeIds.Keys)
            endpointKeyToNodeId.Remove(sharedLeaf);

        foreach (KeyValuePair<string, string> dataRoot in uniqueIndexedDataSourceRootNodeIds)
        {
            if (ambiguousIndexedDataSourceRootNodeIds.ContainsKey(dataRoot.Key))
                continue;

            endpointKeyToNodeId.TryAdd(dataRoot.Key, dataRoot.Value);
        }

        foreach (KeyValuePair<string, List<string>> dataRoot in ambiguousIndexedDataSourceRootNodeIds)
            ambiguousSharedTerraformLeafNodeIds[dataRoot.Key] = dataRoot.Value;

        return endpointKeyToNodeId;
    }

    private static void RememberIndexedDataSourceRoot(
        string dataRoot,
        string nodeId,
        Dictionary<string, string> uniqueIndexedDataSourceRootNodeIds,
        Dictionary<string, List<string>> ambiguousIndexedDataSourceRootNodeIds)
    {
        if (ambiguousIndexedDataSourceRootNodeIds.ContainsKey(dataRoot))
        {
            ambiguousIndexedDataSourceRootNodeIds[dataRoot].Add(nodeId);

            return;
        }

        if (!uniqueIndexedDataSourceRootNodeIds.TryAdd(dataRoot, nodeId))
        {
            string firstNodeId = uniqueIndexedDataSourceRootNodeIds[dataRoot];
            uniqueIndexedDataSourceRootNodeIds.Remove(dataRoot);
            ambiguousIndexedDataSourceRootNodeIds[dataRoot] = [firstNodeId, nodeId];
        }
    }

    private static string NormalizeAliasTargetNodeId(string aliasTargetNodeId)
    {
        string trimmed = aliasTargetNodeId.Trim();

        if (GraphAzureInventoryReconciliationAnalyzer.LooksLikeArmResourceId(trimmed))
            return GraphAzureInventoryReconciliationAnalyzer.NormalizeArmResourceId(trimmed);

        return TopologyProposalRelationshipEndpointIndex.NormalizeSyntheticEndpointReference(trimmed)
               ?? trimmed;
    }

    private static void RegisterDeclaredEndpointAliasMapping(
        Dictionary<string, string> endpointKeyToNodeId,
        string aliasKey,
        string resolvedNodeId,
        bool aliasTargetResolves)
    {
        if (aliasTargetResolves)
            endpointKeyToNodeId[aliasKey] = resolvedNodeId;
        else
            endpointKeyToNodeId.TryAdd(aliasKey, resolvedNodeId);
    }

    private static string MapRelationshipType(RelationshipType relationshipType) =>
        relationshipType == RelationshipType.AuthenticatesWith
            ? GraphEdgeTypes.DependsOn
            : GraphEdgeTypes.ConnectsTo;

    private static bool TryResolveNodeId(
        string candidate,
        Dictionary<string, string> endpointKeyToNodeId,
        HashSet<string> unindexedTerraformEndpointIdentities,
        HashSet<string> indexedTerraformEndpointIdentities,
        out string nodeId)
    {
        if (string.IsNullOrWhiteSpace(candidate))
        {
            nodeId = string.Empty;
            return false;
        }

        string trimmedCandidate =
            TopologyProposalRelationshipEndpointIndex.CanonicalizeTerraformEndpointReferenceForLookup(candidate.Trim());

        if (TryResolveMappedNodeId(trimmedCandidate, endpointKeyToNodeId, out nodeId))
            return true;

        string? normalizedSynthetic =
            TopologyProposalRelationshipEndpointIndex.NormalizeSyntheticEndpointReference(trimmedCandidate);

        if (normalizedSynthetic is not null
            && TryResolveMappedNodeId(normalizedSynthetic, endpointKeyToNodeId, out nodeId))
        {
            return true;
        }

        string? terraformEndpointIdentity =
            TopologyProposalTerraformSourceIdHeuristics.TryNormalizeTerraformEndpointIdentity(trimmedCandidate);

        if (terraformEndpointIdentity is not null
            && TryResolveMappedNodeId(terraformEndpointIdentity, endpointKeyToNodeId, out nodeId))
        {
            return true;
        }

        if (TryResolveStrippedTerraformInstanceKey(
                trimmedCandidate,
                endpointKeyToNodeId,
                unindexedTerraformEndpointIdentities,
                indexedTerraformEndpointIdentities,
                out nodeId!))
        {
            nodeId = FollowEndpointAliasChain(nodeId, endpointKeyToNodeId);
            return true;
        }

        if (GraphAzureInventoryReconciliationAnalyzer.LooksLikeArmResourceId(trimmedCandidate)
            && TryResolveMappedNodeId(
                GraphAzureInventoryReconciliationAnalyzer.NormalizeArmResourceId(trimmedCandidate),
                endpointKeyToNodeId,
                out nodeId))
        {
            return true;
        }

        string normalizedCandidate =
            TopologyProposalRequiredControlKeys.NormalizeManifestEndpointIdentity(trimmedCandidate);

        if (!string.Equals(normalizedCandidate, trimmedCandidate, StringComparison.Ordinal)
            && TryResolveMappedNodeId(normalizedCandidate, endpointKeyToNodeId, out nodeId))
        {
            return true;
        }

        nodeId = string.Empty;
        return false;
    }

    private static bool TryResolveMappedNodeId(
        string endpointKey,
        Dictionary<string, string> endpointKeyToNodeId,
        out string nodeId)
    {
        if (!endpointKeyToNodeId.TryGetValue(endpointKey, out nodeId!))
            return false;

        nodeId = ResolveAliasChainTerminal(nodeId, endpointKeyToNodeId);
        return true;
    }

    private static string ResolveAliasChainTerminal(
        string aliasTarget,
        Dictionary<string, string> endpointKeyToNodeId)
    {
        string current = FollowEndpointAliasChain(aliasTarget, endpointKeyToNodeId);

        if (!GraphAzureInventoryReconciliationAnalyzer.LooksLikeArmResourceId(current))
            return current;

        string normalizedArmId = GraphAzureInventoryReconciliationAnalyzer.NormalizeArmResourceId(current);

        if (endpointKeyToNodeId.TryGetValue(normalizedArmId, out string? mappedNodeId))
            return ResolveAliasChainTerminal(mappedNodeId, endpointKeyToNodeId);

        return normalizedArmId;
    }

    private static string FollowEndpointAliasChain(
        string resolvedNodeId,
        Dictionary<string, string> endpointKeyToNodeId)
    {
        string current = resolvedNodeId.Trim();
        HashSet<string> visited = new(StringComparer.OrdinalIgnoreCase) { current };

        while (endpointKeyToNodeId.TryGetValue(current, out string? next))
        {
            string trimmedNext = next.Trim();

            if (string.Equals(current, trimmedNext, StringComparison.OrdinalIgnoreCase))
                break;

            if (!visited.Add(trimmedNext))
                break;

            current = trimmedNext;
        }

        return current;
    }

    private static bool TryResolveStrippedTerraformInstanceKey(
        string trimmedCandidate,
        Dictionary<string, string> endpointKeyToNodeId,
        HashSet<string> unindexedTerraformEndpointIdentities,
        HashSet<string> indexedTerraformEndpointIdentities,
        out string nodeId)
    {
        string? withoutInstanceKey = TerraformAzurermResourceTypeParser.TryStripTrailingInstanceKey(trimmedCandidate);

        if (withoutInstanceKey is null)
        {
            nodeId = string.Empty;
            return false;
        }

        string? strippedIdentity =
            TopologyProposalTerraformSourceIdHeuristics.TryNormalizeTerraformEndpointIdentity(withoutInstanceKey);

        if (strippedIdentity is not null
            && unindexedTerraformEndpointIdentities.Contains(strippedIdentity)
            && !indexedTerraformEndpointIdentities.Contains(strippedIdentity)
            && endpointKeyToNodeId.TryGetValue(strippedIdentity, out nodeId!))
        {
            return true;
        }

        nodeId = string.Empty;
        return false;
    }

    private static List<string> ResolveEndpointNodeIds(
        string candidate,
        IReadOnlyList<GraphNode> topologyNodes,
        Dictionary<string, string> endpointKeyToNodeId,
        HashSet<string> unindexedTerraformEndpointIdentities,
        HashSet<string> indexedTerraformEndpointIdentities,
        HashSet<string> ambiguousIndexedTerraformEndpointIdentities,
        Dictionary<string, List<string>> ambiguousIndexedTerraformEndpointNodeIds,
        Dictionary<string, List<string>> ambiguousSharedTerraformLeafNodeIds)
    {
        if (!string.IsNullOrWhiteSpace(candidate))
        {
            string canonicalCandidate =
                TopologyProposalRelationshipEndpointIndex.CanonicalizeTerraformEndpointReferenceForLookup(candidate.Trim());

            if (ambiguousSharedTerraformLeafNodeIds.TryGetValue(canonicalCandidate, out List<string>? sharedLeafNodes))
                return sharedLeafNodes;
        }

        if (TryResolveNodeId(
                candidate,
                endpointKeyToNodeId,
                unindexedTerraformEndpointIdentities,
                indexedTerraformEndpointIdentities,
                out string nodeId))
        {
            return [nodeId];
        }

        string? strippedIdentity = ResolveAmbiguousIndexedTerraformRootIdentity(
            candidate,
            ambiguousIndexedTerraformEndpointIdentities);

        if (strippedIdentity is not null
            && ambiguousIndexedTerraformEndpointNodeIds.TryGetValue(strippedIdentity, out List<string>? nodeIds))
        {
            return nodeIds;
        }

        return [];
    }

    private static string? ResolveAmbiguousIndexedTerraformRootIdentity(
        string candidate,
        HashSet<string> ambiguousIndexedTerraformEndpointIdentities)
    {
        if (string.IsNullOrWhiteSpace(candidate))
        {
            return null;
        }

        string trimmedCandidate = candidate.Trim();
        string? terraformEndpointIdentity =
            TopologyProposalTerraformSourceIdHeuristics.TryNormalizeTerraformEndpointIdentity(trimmedCandidate);

        string identityForInstanceCheck = terraformEndpointIdentity ?? trimmedCandidate;
        string? explicitInstanceStripped =
            TerraformAzurermResourceTypeParser.TryStripTrailingInstanceKey(identityForInstanceCheck);

        if (explicitInstanceStripped is not null
            && !string.Equals(explicitInstanceStripped, identityForInstanceCheck, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        if (terraformEndpointIdentity is not null
            && ambiguousIndexedTerraformEndpointIdentities.Contains(terraformEndpointIdentity))
        {
            return terraformEndpointIdentity;
        }

        string? withoutInstanceKey = TerraformAzurermResourceTypeParser.TryStripTrailingInstanceKey(trimmedCandidate);

        if (withoutInstanceKey is null)
        {
            return null;
        }

        string? strippedIdentity =
            TopologyProposalTerraformSourceIdHeuristics.TryNormalizeTerraformEndpointIdentity(withoutInstanceKey);

        if (strippedIdentity is not null
            && ambiguousIndexedTerraformEndpointIdentities.Contains(strippedIdentity))
        {
            return strippedIdentity;
        }

        return ambiguousIndexedTerraformEndpointIdentities.Contains(withoutInstanceKey)
            ? withoutInstanceKey
            : null;
    }

    /// <summary>
    ///     Terraform data sources are <c>data.&lt;type&gt;.&lt;name&gt;</c>, including inside a module
    ///     (<c>module.network.data.azurerm_app_service.main</c>). A module whose name is <c>data</c>
    ///     (<c>module.data.azurerm_app_service.main</c>) is a managed resource.
    /// </summary>
    private static bool IsTerraformDataSourceAddress(string terraformAddress)
    {
        string? leaf =
            TopologyProposalTerraformSourceIdHeuristics.TryNormalizeTerraformEndpointIdentity(terraformAddress);

        if (leaf is null
            || !terraformAddress.EndsWith(leaf, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        int typeIndex = terraformAddress.Length - leaf.Length;
        const string dataPrefix = "data.";

        if (typeIndex < dataPrefix.Length)
            return false;

        if (!terraformAddress.AsSpan(typeIndex - dataPrefix.Length, dataPrefix.Length)
                .Equals(dataPrefix, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        int dataSegmentStart = typeIndex - dataPrefix.Length;

        if (dataSegmentStart == 0)
            return true;

        if (terraformAddress[dataSegmentStart - 1] != '.')
            return false;

        int previousEnd = dataSegmentStart - 1;
        int dotBeforePrevious = previousEnd == 0
            ? -1
            : terraformAddress.LastIndexOf('.', previousEnd - 1);
        int previousStart = dotBeforePrevious + 1;
        int previousLength = previousEnd - previousStart;

        if (previousLength <= 0)
            return true;

        ReadOnlySpan<char> previous = terraformAddress.AsSpan(previousStart, previousLength);

        return !previous.Equals("module", StringComparison.OrdinalIgnoreCase);
    }
}

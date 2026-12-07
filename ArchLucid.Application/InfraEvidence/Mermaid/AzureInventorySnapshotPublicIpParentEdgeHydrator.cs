using ArchLucid.Contracts.Persistence.Graph;
using ArchLucid.Core.AzureExtractor;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.KnowledgeGraph;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence.Mermaid;

/// <summary>Restores observed public-IP exposure edges from flattened inventory properties.</summary>
internal static class AzureInventorySnapshotPublicIpParentEdgeHydrator
{
    public static void AddMissingParentEdges(
        AzureInventorySnapshotDetailReadModel snapshot,
        Dictionary<string, string> nodeIdByArmId,
        List<GraphEdge> edges,
        HashSet<string> edgeKeys,
        AzureInventorySnapshotPropertyIndex? propertyIndex = null)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(nodeIdByArmId);
        ArgumentNullException.ThrowIfNull(edges);
        ArgumentNullException.ThrowIfNull(edgeKeys);

        IReadOnlyDictionary<Guid, List<AzureInventoryResourcePropertyReadModel>> propertiesByRowId =
            (propertyIndex ?? AzureInventorySnapshotPropertyIndex.Create(snapshot)).ByResourceRowId;

        foreach (AzureInventoryResourceRecord resource in snapshot.Resources)
        {
            if (string.IsNullOrWhiteSpace(resource.ResourceType)
                || !resource.ResourceType.Contains("publicIPAddresses", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (string.IsNullOrWhiteSpace(resource.AzureResourceId))
            {
                continue;
            }

            string publicIpArmId = ArmResourceIdNormalizer.Normalize(resource.AzureResourceId);

            if (!nodeIdByArmId.TryGetValue(publicIpArmId, out string? publicIpNodeId)
                || !propertiesByRowId.TryGetValue(resource.ResourceRowId, out List<AzureInventoryResourcePropertyReadModel>? properties))
            {
                continue;
            }

            foreach (string parentArmId in ResolveParentArmIds(properties))
            {
                TryAddPublicIpParentEdge(
                    edges,
                    edgeKeys,
                    nodeIdByArmId,
                    publicIpNodeId,
                    parentArmId);
            }
        }

        AddReverseNicReferencingPublicIpEdges(snapshot, nodeIdByArmId, edges, edgeKeys, propertyIndex);
    }

    private static void AddReverseNicReferencingPublicIpEdges(
        AzureInventorySnapshotDetailReadModel snapshot,
        Dictionary<string, string> nodeIdByArmId,
        List<GraphEdge> edges,
        HashSet<string> edgeKeys,
        AzureInventorySnapshotPropertyIndex? propertyIndex)
    {
        IReadOnlyDictionary<Guid, List<AzureInventoryResourcePropertyReadModel>> propertiesByRowId =
            (propertyIndex ?? AzureInventorySnapshotPropertyIndex.Create(snapshot)).ByResourceRowId;

        List<(string ResourceArmId, IReadOnlyDictionary<string, string> Properties)> indexedResources = [];

        foreach (AzureInventoryResourceRecord resource in snapshot.Resources)
        {
            if (string.IsNullOrWhiteSpace(resource.AzureResourceId)
                || !propertiesByRowId.TryGetValue(resource.ResourceRowId, out List<AzureInventoryResourcePropertyReadModel>? rows))
            {
                continue;
            }

            Dictionary<string, string> propertyBag = new(StringComparer.OrdinalIgnoreCase);

            foreach (AzureInventoryResourcePropertyReadModel row in rows)
            {
                if (row.IsRedacted || string.IsNullOrWhiteSpace(row.PropertyValue))
                {
                    continue;
                }

                propertyBag[row.PropertyKey] = row.PropertyValue;
            }

            indexedResources.Add((resource.AzureResourceId, propertyBag));
        }

        foreach (AzureInventoryResourceRecord publicIp in snapshot.Resources)
        {
            if (string.IsNullOrWhiteSpace(publicIp.ResourceType)
                || !publicIp.ResourceType.Contains("publicIPAddresses", StringComparison.OrdinalIgnoreCase)
                || string.IsNullOrWhiteSpace(publicIp.AzureResourceId))
            {
                continue;
            }

            string publicIpArmId = ArmResourceIdNormalizer.Normalize(publicIp.AzureResourceId);

            if (!nodeIdByArmId.TryGetValue(publicIpArmId, out string? publicIpNodeId))
            {
                continue;
            }

            HashSet<string> nicParents = new(StringComparer.OrdinalIgnoreCase);
            AzureInventoryPublicIpReverseNicAttachmentResolver.CollectNicParentsReferencingPublicIp(
                publicIpArmId,
                indexedResources,
                nicParents);

            foreach (string nicParent in nicParents)
            {
                TryAddPublicIpParentEdge(edges, edgeKeys, nodeIdByArmId, publicIpNodeId, nicParent);
            }
        }
    }

    private static void TryAddPublicIpParentEdge(
        List<GraphEdge> edges,
        HashSet<string> edgeKeys,
        Dictionary<string, string> nodeIdByArmId,
        string publicIpNodeId,
        string parentArmId)
    {
        foreach (string parentNodeId in AzureInventoryArmEndpointNodeResolver.ResolveRelatedNodeIds(
                     nodeIdByArmId,
                     parentArmId))
        {
            AzureInventorySnapshotGraphEdgeAppender.TryAdd(
                edges, edgeKeys, publicIpNodeId, parentNodeId,
                GraphEdgeTypes.Exposes, GraphEdgeInferenceSources.InventoryPublicIp,
                label: GraphEdgeTypes.Exposes,
                promoteStrongerProvenance: false, preserveNullProvenance: true);
        }
    }

    private static IReadOnlyList<string> ResolveParentArmIds(
        IReadOnlyList<AzureInventoryResourcePropertyReadModel> properties)
    {
        HashSet<string> parentArmIds = new(StringComparer.OrdinalIgnoreCase);

        foreach (AzureInventoryResourcePropertyReadModel property in properties)
        {
            AzureInventoryPublicIpAttachmentParentResolver.TryCollectParentArmId(
                property.PropertyKey,
                property.PropertyValue,
                property.IsRedacted,
                parentArmIds);
        }

        return parentArmIds
            .Where(parentArmId => !string.IsNullOrWhiteSpace(parentArmId))
            .OrderBy(parentArmId => parentArmId, StringComparer.Ordinal)
            .ToList();
    }

}

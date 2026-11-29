using ArchLucid.Core.AzureExtractor;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.KnowledgeGraph;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence;

/// <summary>Links AKS node-pool scale sets to their managed cluster via stored node resource group.</summary>
internal static class AzureInventoryVmssToManagedClusterEdgeMapper
{
    private const decimal ObservedFactConfidence = 1.0m;

    private const string ManagedClusterResourceType = "Microsoft.ContainerService/managedClusters";

    private const string ScaleSetResourceType = "Microsoft.Compute/virtualMachineScaleSets";

    public static void MapNodePools(
        IReadOnlyList<AzureExtractorExtendedResourceRow> resources,
        List<AzureInventoryResourceRelationshipWrite> relationships,
        HashSet<string> relationshipKeys)
    {
        ArgumentNullException.ThrowIfNull(resources);
        ArgumentNullException.ThrowIfNull(relationships);
        ArgumentNullException.ThrowIfNull(relationshipKeys);

        if (!AzureInventoryRelationshipAssociationTypes.TryGet(
                AzureInventoryRelationshipAssociationTypes.VmssToManagedCluster,
                out AzureInventoryRelationshipAssociationTypeDefinition? definition)
            || definition is null)
        {
            return;
        }

        Dictionary<string, string> clusterIdsByNodeResourceGroupScope = resources
            .Where(resource => resource.ResourceType.Equals(
                ManagedClusterResourceType,
                StringComparison.OrdinalIgnoreCase))
            .Select(resource => new
            {
                ClusterId = ArmResourceIdNormalizer.Normalize(resource.AzureResourceId),
                NodeResourceGroupScope = GetClusterNodeResourceGroupScope(resource),
            })
            .Where(row => row.NodeResourceGroupScope is not null)
            .GroupBy(row => row.NodeResourceGroupScope!, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(
                group => group.Key,
                group => group.First().ClusterId,
                StringComparer.OrdinalIgnoreCase);

        if (clusterIdsByNodeResourceGroupScope.Count == 0)
        {
            return;
        }

        foreach (AzureExtractorExtendedResourceRow scaleSet in resources.Where(IsScaleSet))
        {
            string? scaleSetResourceGroupScope = GetResourceGroupScope(scaleSet.AzureResourceId);

            if (scaleSetResourceGroupScope is null
                || !clusterIdsByNodeResourceGroupScope.TryGetValue(
                    scaleSetResourceGroupScope,
                    out string? clusterId))
            {
                continue;
            }

            AddRelationship(
                scaleSet,
                clusterId,
                definition,
                relationships,
                relationshipKeys);
        }
    }

    private static bool IsScaleSet(AzureExtractorExtendedResourceRow resource)
    {
        return resource.ResourceType.Equals(
            ScaleSetResourceType,
            StringComparison.OrdinalIgnoreCase);
    }

    private static string? GetClusterNodeResourceGroupScope(AzureExtractorExtendedResourceRow cluster)
    {
        string? nodeResourceGroup = ReadProperty(cluster, "nodeResourceGroup");
        return string.IsNullOrWhiteSpace(nodeResourceGroup)
            ? null
            : GetResourceGroupScope(cluster.AzureResourceId, nodeResourceGroup.Trim());
    }

    private static string? GetResourceGroupScope(string resourceId, string? resourceGroupOverride = null)
    {
        string[] segments = ArmResourceIdNormalizer.Normalize(resourceId)
            .Split('/', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        if (segments.Length < 4 || segments[0] != "subscriptions" || segments[2] != "resourcegroups")
            return null;

        return $"/subscriptions/{segments[1]}/resourcegroups/{resourceGroupOverride ?? segments[3]}";
    }

    private static string? ReadProperty(
        AzureExtractorExtendedResourceRow resource,
        string propertyName)
    {
        return resource.Properties.TryGetValue(propertyName, out string? value)
            ? value
            : null;
    }

    private static void AddRelationship(
        AzureExtractorExtendedResourceRow scaleSet,
        string clusterId,
        AzureInventoryRelationshipAssociationTypeDefinition definition,
        List<AzureInventoryResourceRelationshipWrite> relationships,
        HashSet<string> relationshipKeys)
    {
        string fromResourceId = ArmResourceIdNormalizer.Normalize(scaleSet.AzureResourceId);
        string key = $"{fromResourceId}|{definition.AssociationType}|{clusterId}|{(int)ProvenanceKind.ObservedFact}";

        if (!relationshipKeys.Add(key))
        {
            return;
        }

        relationships.Add(new AzureInventoryResourceRelationshipWrite
        {
            FromAzureResourceId = fromResourceId,
            ToAzureResourceId = clusterId,
            RelationshipType = definition.DefaultGraphEdgeType,
            ProvenanceKind = ProvenanceKind.ObservedFact,
            Confidence = ObservedFactConfidence,
            InferenceSource = definition.DefaultInferenceSource,
        });
    }
}

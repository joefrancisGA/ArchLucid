using ArchLucid.Core.InfraEvidence;
using ArchLucid.KnowledgeGraph;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

/// <summary>
/// Storage accounts the snapshot links to an AI Search index backing store (FND-188).
/// Uses observed inventory relationships only — no inferred index payloads.
/// </summary>
public static class AiRetrievalStoreIndexBackingStoreCatalog
{
    private static readonly string[] LinkingEdgeTypes =
    [
        GraphEdgeTypes.DependsOn,
        GraphEdgeTypes.ConnectsTo,
        GraphEdgeTypes.RelatesTo,
    ];

    public static bool IsLinkedBackingStorage(
        AzureInventorySnapshotDetailReadModel snapshot,
        string storageArmId)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        if (string.IsNullOrWhiteSpace(storageArmId))
        {
            return false;
        }

        return ListLinkedBackingStorageArmIds(snapshot).Contains(storageArmId, StringComparer.OrdinalIgnoreCase);
    }

    public static IReadOnlySet<string> ListSearchArmIdsLinkedToStorage(
        AzureInventorySnapshotDetailReadModel snapshot,
        string storageArmId)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        HashSet<string> searchArmIds = new(StringComparer.OrdinalIgnoreCase);

        if (string.IsNullOrWhiteSpace(storageArmId))
        {
            return searchArmIds;
        }

        Dictionary<string, string> resourceTypeByArmId = snapshot.Resources
            .Where(resource => !string.IsNullOrWhiteSpace(resource.AzureResourceId))
            .ToDictionary(resource => resource.AzureResourceId, resource => resource.ResourceType, StringComparer.OrdinalIgnoreCase);

        foreach (AzureInventoryResourceRelationshipReadModel relationship in snapshot.Relationships)
        {
            if (!LinkingEdgeTypes.Contains(relationship.RelationshipType, StringComparer.OrdinalIgnoreCase))
            {
                continue;
            }

            if (relationship.ToAzureResourceId.Equals(storageArmId, StringComparison.OrdinalIgnoreCase)
                && resourceTypeByArmId.TryGetValue(relationship.FromAzureResourceId, out string? fromType)
                && fromType.Equals("Microsoft.Search/searchServices", StringComparison.OrdinalIgnoreCase))
            {
                searchArmIds.Add(relationship.FromAzureResourceId);
            }

            if (relationship.FromAzureResourceId.Equals(storageArmId, StringComparison.OrdinalIgnoreCase)
                && resourceTypeByArmId.TryGetValue(relationship.ToAzureResourceId, out string? toType)
                && toType.Equals("Microsoft.Search/searchServices", StringComparison.OrdinalIgnoreCase))
            {
                searchArmIds.Add(relationship.ToAzureResourceId);
            }
        }

        return searchArmIds;
    }

    private static HashSet<string> ListLinkedBackingStorageArmIds(AzureInventorySnapshotDetailReadModel snapshot)
    {
        HashSet<string> storageArmIds = new(StringComparer.OrdinalIgnoreCase);

        Dictionary<string, string> resourceTypeByArmId = snapshot.Resources
            .Where(resource => !string.IsNullOrWhiteSpace(resource.AzureResourceId))
            .ToDictionary(resource => resource.AzureResourceId, resource => resource.ResourceType, StringComparer.OrdinalIgnoreCase);

        foreach (AzureInventoryResourceRelationshipReadModel relationship in snapshot.Relationships)
        {
            if (!LinkingEdgeTypes.Contains(relationship.RelationshipType, StringComparer.OrdinalIgnoreCase))
            {
                continue;
            }

            if (resourceTypeByArmId.TryGetValue(relationship.FromAzureResourceId, out string? fromType)
                && fromType.Equals("Microsoft.Search/searchServices", StringComparison.OrdinalIgnoreCase)
                && resourceTypeByArmId.TryGetValue(relationship.ToAzureResourceId, out string? toType)
                && toType.Equals("Microsoft.Storage/storageAccounts", StringComparison.OrdinalIgnoreCase))
            {
                storageArmIds.Add(relationship.ToAzureResourceId);
            }

            if (resourceTypeByArmId.TryGetValue(relationship.ToAzureResourceId, out string? reverseToType)
                && reverseToType.Equals("Microsoft.Search/searchServices", StringComparison.OrdinalIgnoreCase)
                && resourceTypeByArmId.TryGetValue(relationship.FromAzureResourceId, out string? reverseFromType)
                && reverseFromType.Equals("Microsoft.Storage/storageAccounts", StringComparison.OrdinalIgnoreCase))
            {
                storageArmIds.Add(relationship.FromAzureResourceId);
            }
        }

        return storageArmIds;
    }
}
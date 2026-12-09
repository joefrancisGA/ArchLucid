using ArchLucid.Core.InfraEvidence;
using ArchLucid.KnowledgeGraph;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

/// <summary>
/// Whether the snapshot carries enough evidence to discuss index-level ACL / auth (FND-188).
/// Absence is InsufficientEvidence — not "integrity intact."
/// </summary>
public static class AiRetrievalStoreSearchIndexAclEvidence
{
    public static bool HasSnapshotEvidence(
        AzureInventorySnapshotDetailReadModel snapshot,
        string searchServiceArmId)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        if (string.IsNullOrWhiteSpace(searchServiceArmId))
        {
            return false;
        }

        AzureInventoryResourceRecord? searchResource = snapshot.Resources
            .FirstOrDefault(resource => resource.AzureResourceId.Equals(searchServiceArmId, StringComparison.OrdinalIgnoreCase));

        if (searchResource is null)
        {
            return false;
        }

        if (snapshot.Properties.Any(property => property.ResourceRowId == searchResource.ResourceRowId
                && IsIndexOrAuthPropertyKey(property.PropertyKey)))
        {
            return true;
        }

        if (snapshot.Relationships.Any(relationship =>
                (relationship.FromAzureResourceId.Equals(searchServiceArmId, StringComparison.OrdinalIgnoreCase)
                 || relationship.ToAzureResourceId.StartsWith(searchServiceArmId + "/", StringComparison.OrdinalIgnoreCase))
                && relationship.ToAzureResourceId.Contains("/indexes/", StringComparison.OrdinalIgnoreCase)))
        {
            return true;
        }

        return snapshot.Relationships.Any(relationship =>
            relationship.FromAzureResourceId.Equals(searchServiceArmId, StringComparison.OrdinalIgnoreCase)
            && relationship.RelationshipType.Contains("index", StringComparison.OrdinalIgnoreCase));
    }

    public static bool RequiresInsufficientEvidenceForRetrievalWrite(
        AzureInventorySnapshotDetailReadModel snapshot,
        PrivilegePathCandidate candidate)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(candidate);

        if (!AiRetrievalStoreWriteExposureMatcher.IsRetrievalStoreWritePath(candidate, snapshot))
        {
            return false;
        }

        HashSet<string> searchArmIds = new(StringComparer.OrdinalIgnoreCase);

        foreach (PrivilegePathEdge hop in candidate.Hops)
        {
            if (!hop.EdgeType.Equals(GraphEdgeTypes.CanWrite, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            AzureInventoryResourceRecord? resource = snapshot.Resources
                .FirstOrDefault(row => row.AzureResourceId.Equals(hop.ToNodeId, StringComparison.OrdinalIgnoreCase));

            if (resource is null)
            {
                continue;
            }

            if (resource.ResourceType.Equals("Microsoft.Search/searchServices", StringComparison.OrdinalIgnoreCase))
            {
                searchArmIds.Add(resource.AzureResourceId);
            }

            if (resource.ResourceType.Equals("Microsoft.Storage/storageAccounts", StringComparison.OrdinalIgnoreCase))
            {
                foreach (string searchArm in AiRetrievalStoreIndexBackingStoreCatalog.ListSearchArmIdsLinkedToStorage(
                             snapshot,
                             resource.AzureResourceId))
                {
                    searchArmIds.Add(searchArm);
                }
            }
        }

        if (searchArmIds.Count == 0)
        {
            return true;
        }

        return searchArmIds.Any(searchArm => !HasSnapshotEvidence(snapshot, searchArm));
    }

    private static bool IsIndexOrAuthPropertyKey(string? propertyKey)
    {
        if (string.IsNullOrWhiteSpace(propertyKey))
        {
            return false;
        }

        return propertyKey.Contains("auth", StringComparison.OrdinalIgnoreCase)
            || propertyKey.Contains("key", StringComparison.OrdinalIgnoreCase)
            || propertyKey.Contains("index", StringComparison.OrdinalIgnoreCase)
            || propertyKey.Contains("encryption", StringComparison.OrdinalIgnoreCase)
            || propertyKey.Contains("disableLocalAuth", StringComparison.OrdinalIgnoreCase);
    }
}
using ArchLucid.Core.InfraEvidence;
using ArchLucid.KnowledgeGraph;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

/// <summary>Privilege paths that grant write access to a retrieval store (FND-188).</summary>
public static class AiRetrievalStoreWriteExposureMatcher
{
    public static bool IsRetrievalStoreWritePath(
        PrivilegePathCandidate candidate,
        AzureInventorySnapshotDetailReadModel snapshot)
    {
        ArgumentNullException.ThrowIfNull(candidate);
        ArgumentNullException.ThrowIfNull(snapshot);

        foreach (PrivilegePathEdge hop in candidate.Hops)
        {
            if (!hop.EdgeType.Equals(GraphEdgeTypes.CanWrite, StringComparison.OrdinalIgnoreCase)
                && !hop.EdgeType.Equals(GraphEdgeTypes.HasRole, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            string targetNode = hop.ToNodeId;
            AzureInventoryResourceRecord? resource = snapshot.Resources
                .FirstOrDefault(row => row.AzureResourceId.Equals(targetNode, StringComparison.OrdinalIgnoreCase));

            if (resource is null)
            {
                continue;
            }

            if (AiRetrievalStoreResourceMatcher.IsRetrievalStoreResourceType(resource.ResourceType)
                && hop.EdgeType.Equals(GraphEdgeTypes.CanWrite, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }
}
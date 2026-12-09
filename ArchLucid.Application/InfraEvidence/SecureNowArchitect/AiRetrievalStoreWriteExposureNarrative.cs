using ArchLucid.Core.InfraEvidence;
using ArchLucid.KnowledgeGraph;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

/// <summary>FND-188 copy: who can modify the retrieval store and when evidence is insufficient.</summary>
public static class AiRetrievalStoreWriteExposureNarrative
{
    public static string AugmentTitle(string title, IReadOnlyDictionary<string, string?>? metadata)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);

        if (!HasRetrievalWriteExposure(metadata))
        {
            return title;
        }

        if (title.StartsWith("Retrieval store write exposure:", StringComparison.OrdinalIgnoreCase))
        {
            return title;
        }

        return $"Retrieval store write exposure: {title}";
    }

    public static string AugmentDescription(
        string description,
        IReadOnlyDictionary<string, string?>? metadata,
        PrivilegePathCandidate candidate,
        AzureInventorySnapshotDetailReadModel snapshot)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(description);

        if (!HasRetrievalWriteExposure(metadata))
        {
            return description;
        }

        string actorLabel = ResolveWriteActorLabel(candidate);
        string storeLabel = ResolveRetrievalStoreLabel(candidate, snapshot);
        string modifierSentence =
            $"Identity {actorLabel} has a privilege path that may modify retrieval store {storeLabel}.";

        if (HasIndexAclInsufficient(metadata))
        {
            return $"{modifierSentence} Snapshot lacks index-level ACL or authentication evidence for this search service — integrity cannot be attested.";
        }

        return $"{modifierSentence} {description}";
    }

    private static bool HasRetrievalWriteExposure(IReadOnlyDictionary<string, string?>? metadata)
    {
        if (metadata is null)
        {
            return false;
        }

        return metadata.TryGetValue(SecureNowArchitectConstants.AiRetrievalStoreWriteExposureMetadataKey, out string? flag)
            && string.Equals(flag, "true", StringComparison.OrdinalIgnoreCase);
    }

    private static bool HasIndexAclInsufficient(IReadOnlyDictionary<string, string?>? metadata)
    {
        if (metadata is null)
        {
            return false;
        }

        return metadata.TryGetValue(SecureNowArchitectConstants.AiRetrievalStoreIndexAclInsufficientMetadataKey, out string? flag)
            && string.Equals(flag, "true", StringComparison.OrdinalIgnoreCase);
    }

    private static string ResolveWriteActorLabel(PrivilegePathCandidate candidate)
    {
        PrivilegePathEdge? writeHop = candidate.Hops.LastOrDefault(hop =>
            hop.EdgeType.Equals(GraphEdgeTypes.CanWrite, StringComparison.OrdinalIgnoreCase));

        if (writeHop is null)
        {
            return "on this path";
        }

        string fromNode = writeHop.FromNodeId;

        if (fromNode.StartsWith("principal:", StringComparison.OrdinalIgnoreCase))
        {
            return fromNode;
        }

        return fromNode;
    }

    private static string ResolveRetrievalStoreLabel(
        PrivilegePathCandidate candidate,
        AzureInventorySnapshotDetailReadModel snapshot)
    {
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
                return resource.AzureResourceId;
            }

            if (resource.ResourceType.Equals("Microsoft.Storage/storageAccounts", StringComparison.OrdinalIgnoreCase))
            {
                return resource.AzureResourceId;
            }
        }

        return candidate.TerminalScopeNodeId;
    }
}
using ArchLucid.Core.InfraEvidence;
using ArchLucid.KnowledgeGraph;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

/// <summary>Identifies paths that originate from a compromised AI workload identity chain (FND-187).</summary>
public static class AiAgentExposurePathMatcher
{
    public static bool PathOriginatesFromAiWorkload(
        IReadOnlyList<SecurityEvidencePathHopRecord> hops,
        AzureInventorySnapshotDetailReadModel snapshot)
    {
        ArgumentNullException.ThrowIfNull(hops);
        ArgumentNullException.ThrowIfNull(snapshot);

        if (hops.Count == 0)
        {
            return false;
        }

        string originNodeId = hops[0].FromNodeId;

        return TryResolveWorkloadArmId(originNodeId, snapshot, out _);
    }

    public static bool PrivilegeCandidateOriginatesFromAiWorkload(
        PrivilegePathCandidate candidate,
        AzureInventorySnapshotDetailReadModel snapshot)
    {
        ArgumentNullException.ThrowIfNull(candidate);
        ArgumentNullException.ThrowIfNull(snapshot);

        if (candidate.Hops.Count == 0)
        {
            return false;
        }

        string startNode = candidate.Hops[0].FromNodeId;

        if (TryResolveWorkloadArmId(startNode, snapshot, out _))
        {
            return true;
        }

        return candidate.Hops.Any(hop =>
            hop.EdgeType == GraphEdgeTypes.UsesIdentity
            && TryResolveWorkloadArmId(hop.FromNodeId, snapshot, out _));
    }

    public static IReadOnlySet<Guid> CollectNeighborhoodSeedCloudResourceIds(AzureInventorySnapshotDetailReadModel snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        HashSet<Guid> seeds = [];

        foreach (AzureAiWorkloadRecord workload in AzureAiWorkloadCatalog.List(snapshot))
        {
            if (workload.Resource.CloudResourceId is Guid cloudResourceId && cloudResourceId != Guid.Empty)
            {
                seeds.Add(cloudResourceId);
            }
        }

        return seeds;
    }

    private static bool TryResolveWorkloadArmId(
        string nodeId,
        AzureInventorySnapshotDetailReadModel snapshot,
        out string workloadArmId)
    {
        workloadArmId = string.Empty;

        if (string.IsNullOrWhiteSpace(nodeId))
        {
            return false;
        }

        AzureInventoryResourceRecord? resource = snapshot.Resources
            .FirstOrDefault(row => row.AzureResourceId.Equals(nodeId, StringComparison.OrdinalIgnoreCase));

        if (resource is null)
        {
            return false;
        }

        if (!AzureAiWorkloadClassifier.IsAiWorkloadResourceType(resource.ResourceType))
        {
            return false;
        }

        workloadArmId = resource.AzureResourceId;

        return true;
    }
}
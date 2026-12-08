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
        AzureInventorySnapshotDetailReadModel snapshot) =>
        HopsOriginatesFromAiWorkload(candidate.Hops, snapshot);

    public static bool ReachabilityCandidateOriginatesFromAiWorkload(
        ReachabilityPathCandidate candidate,
        AzureInventorySnapshotDetailReadModel snapshot) =>
        HopsOriginatesFromAiWorkload(candidate.Hops, snapshot);

    public static bool CapabilityToFlowCandidateOriginatesFromAiWorkload(
        CapabilityToFlowCandidate candidate,
        AzureInventorySnapshotDetailReadModel snapshot)
    {
        ArgumentNullException.ThrowIfNull(candidate);
        ArgumentNullException.ThrowIfNull(snapshot);

        if (HopsOriginatesFromAiWorkload(candidate.Hops, snapshot))
        {
            return true;
        }

        if (string.IsNullOrWhiteSpace(candidate.WorkloadIdentityNodeId))
        {
            return false;
        }

        return AzureAiWorkloadIdentityBinder.BindAll(snapshot)
            .Any(binding => binding.HasIdentityBinding
                && !string.IsNullOrWhiteSpace(binding.IdentityNodeId)
                && binding.IdentityNodeId.Equals(candidate.WorkloadIdentityNodeId, StringComparison.OrdinalIgnoreCase));
    }

    public static bool HopsOriginatesFromAiWorkload(
        IReadOnlyList<PrivilegePathEdge> hops,
        AzureInventorySnapshotDetailReadModel snapshot)
    {
        ArgumentNullException.ThrowIfNull(hops);
        ArgumentNullException.ThrowIfNull(snapshot);

        if (hops.Count == 0)
        {
            return false;
        }

        string startNode = hops[0].FromNodeId;

        if (TryResolveWorkloadArmId(startNode, snapshot, out _))
        {
            return true;
        }

        return hops.Any(hop =>
            hop.EdgeType == GraphEdgeTypes.UsesIdentity
            && TryResolveWorkloadArmId(hop.FromNodeId, snapshot, out _));
    }

    public static bool TryResolvePrimaryWorkloadAzureResourceId(
        IReadOnlyList<PrivilegePathEdge> hops,
        AzureInventorySnapshotDetailReadModel snapshot,
        out string workloadArmId)
    {
        workloadArmId = string.Empty;
        ArgumentNullException.ThrowIfNull(hops);
        ArgumentNullException.ThrowIfNull(snapshot);

        if (hops.Count > 0 && TryResolveWorkloadArmId(hops[0].FromNodeId, snapshot, out workloadArmId))
        {
            return true;
        }

        foreach (PrivilegePathEdge hop in hops)
        {
            if (hop.EdgeType == GraphEdgeTypes.UsesIdentity
                && TryResolveWorkloadArmId(hop.FromNodeId, snapshot, out workloadArmId))
            {
                return true;
            }
        }

        return false;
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
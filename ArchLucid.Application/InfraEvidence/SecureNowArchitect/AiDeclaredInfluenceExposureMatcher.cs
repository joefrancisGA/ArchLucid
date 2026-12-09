using ArchLucid.Core.InfraEvidence;
using ArchLucid.KnowledgeGraph;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

/// <summary>Privilege paths where human-declared untrusted content meets AI workload identity reach (FND-190).</summary>
public static class AiDeclaredInfluenceExposureMatcher
{
    public static bool ShouldTagPrivilegePath(
        PrivilegePathCandidate candidate,
        AzureInventorySnapshotDetailReadModel snapshot,
        IReadOnlyList<AiDeclaredInfluenceBinding> declaredInfluenceBindings)
    {
        ArgumentNullException.ThrowIfNull(candidate);
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(declaredInfluenceBindings);

        if (declaredInfluenceBindings.Count == 0)
        {
            return false;
        }

        if (!AiAgentExposurePathMatcher.PrivilegeCandidateOriginatesFromAiWorkload(candidate, snapshot))
        {
            return false;
        }

        if (!AiAgentExposurePathMatcher.TryResolvePrimaryWorkloadAzureResourceId(
                candidate.Hops,
                snapshot,
                out string workloadArmId))
        {
            return false;
        }

        return declaredInfluenceBindings.Any(binding =>
            string.Equals(
                ArmResourceIdNormalizer.Normalize(binding.WorkloadAzureResourceId),
                ArmResourceIdNormalizer.Normalize(workloadArmId),
                StringComparison.OrdinalIgnoreCase));
    }

    public static bool TryResolveBinding(
        PrivilegePathCandidate candidate,
        AzureInventorySnapshotDetailReadModel snapshot,
        IReadOnlyList<AiDeclaredInfluenceBinding> declaredInfluenceBindings,
        out AiDeclaredInfluenceBinding? binding)
    {
        binding = null;

        if (!ShouldTagPrivilegePath(candidate, snapshot, declaredInfluenceBindings))
        {
            return false;
        }

        if (!AiAgentExposurePathMatcher.TryResolvePrimaryWorkloadAzureResourceId(
                candidate.Hops,
                snapshot,
                out string workloadArmId))
        {
            return false;
        }

        binding = declaredInfluenceBindings.FirstOrDefault(candidateBinding =>
            string.Equals(
                ArmResourceIdNormalizer.Normalize(candidateBinding.WorkloadAzureResourceId),
                ArmResourceIdNormalizer.Normalize(workloadArmId),
                StringComparison.OrdinalIgnoreCase));

        return binding is not null;
    }

    public static bool GraphContainsInfluencedByEdge(
        IReadOnlyDictionary<string, List<PrivilegePathEdge>> outgoingEdges)
    {
        ArgumentNullException.ThrowIfNull(outgoingEdges);

        return outgoingEdges.Values
            .SelectMany(static edges => edges)
            .Any(edge => edge.EdgeType == GraphEdgeTypes.InfluencedBy);
    }
}
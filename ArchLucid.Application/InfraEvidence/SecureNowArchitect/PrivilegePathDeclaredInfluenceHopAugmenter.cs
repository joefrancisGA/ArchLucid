using ArchLucid.Core.InfraEvidence;
using ArchLucid.KnowledgeGraph;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

/// <summary>Prepends human-declared <c>INFLUENCED_BY</c> hops onto persisted privilege paths when tagged (FND-190).</summary>
internal static class PrivilegePathDeclaredInfluenceHopAugmenter
{
    public static IReadOnlyList<PrivilegePathEdge> BuildPersistedHops(
        PrivilegePathCandidate candidate,
        AzureInventorySnapshotDetailReadModel snapshot,
        IReadOnlyList<AiDeclaredInfluenceBinding> declaredInfluenceBindings)
    {
        ArgumentNullException.ThrowIfNull(candidate);
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(declaredInfluenceBindings);

        if (!AiDeclaredInfluenceExposureMatcher.TryResolveBinding(
                candidate,
                snapshot,
                declaredInfluenceBindings,
                out AiDeclaredInfluenceBinding? binding)
            || binding is null)
        {
            return candidate.Hops;
        }

        string sourceNodeId = AiDeclaredInfluenceNodeId.Format(binding.SourceLabel);
        string workloadArmId = ArmResourceIdNormalizer.Normalize(binding.WorkloadAzureResourceId);
        string inferenceSource =
            $"{GraphEdgeInferenceSources.HumanDeclaredInfluenceAssertion}:{binding.AssertionId:D}";

        if (candidate.Hops.Count > 0
            && string.Equals(candidate.Hops[0].EdgeType, GraphEdgeTypes.InfluencedBy, StringComparison.OrdinalIgnoreCase)
            && string.Equals(candidate.Hops[0].FromNodeId, sourceNodeId, StringComparison.OrdinalIgnoreCase)
            && string.Equals(candidate.Hops[0].ToNodeId, workloadArmId, StringComparison.OrdinalIgnoreCase))
        {
            return candidate.Hops;
        }

        PrivilegePathEdge influenceHop = new()
        {
            FromNodeId = sourceNodeId,
            ToNodeId = workloadArmId,
            EdgeType = GraphEdgeTypes.InfluencedBy,
            ProvenanceKind = ProvenanceKind.HumanAssertion,
            InferenceSource = inferenceSource,
        };

        List<PrivilegePathEdge> augmented = new(candidate.Hops.Count + 1) { influenceHop };
        augmented.AddRange(candidate.Hops);

        return augmented;
    }
}
using ArchLucid.Core.InfraEvidence;
using ArchLucid.KnowledgeGraph;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

internal static class InventoryPrivilegePathInfluenceAppender
{
    public static IReadOnlyList<AiDeclaredInfluenceBinding> Append(
        AzureInventorySnapshotDetailReadModel snapshot,
        Dictionary<string, List<PrivilegePathEdge>> outgoing,
        IReadOnlyList<SecurityAssetAssertionRecord> assertions,
        DateTime asOfUtc)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(outgoing);
        ArgumentNullException.ThrowIfNull(assertions);

        IReadOnlyList<AiDeclaredInfluenceBinding> bindings =
            AiDeclaredInfluenceCatalog.ListActive(snapshot, assertions, asOfUtc);

        foreach (AiDeclaredInfluenceBinding binding in bindings)
        {
            string sourceNodeId = AiDeclaredInfluenceNodeId.Format(binding.SourceLabel);
            string workloadArmId = ArmResourceIdNormalizer.Normalize(binding.WorkloadAzureResourceId);
            string inferenceSource =
                $"{GraphEdgeInferenceSources.HumanDeclaredInfluenceAssertion}:{binding.AssertionId:D}";

            InventoryPrivilegePathGraph.AddEdge(
                outgoing,
                new PrivilegePathEdge
                {
                    FromNodeId = sourceNodeId,
                    ToNodeId = workloadArmId,
                    EdgeType = GraphEdgeTypes.InfluencedBy,
                    ProvenanceKind = ProvenanceKind.HumanAssertion,
                    InferenceSource = inferenceSource,
                });
        }

        return bindings;
    }
}
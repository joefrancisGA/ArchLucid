using ArchLucid.Core.InfraEvidence;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

/// <summary>Derives materialized binding rows from inventory materialize payloads (FND-186 optional).</summary>
public static class AzureAiWorkloadIdentityBindingMaterializer
{
    public static IReadOnlyList<AzureAiWorkloadIdentityBindingWrite> Materialize(
        IReadOnlyList<AzureInventoryResourceRecord> resources,
        IReadOnlyList<AzureInventoryResourceRelationshipWrite> relationships)
    {
        ArgumentNullException.ThrowIfNull(resources);
        ArgumentNullException.ThrowIfNull(relationships);

        List<AzureInventoryResourceRelationshipReadModel> relationshipReadModels = relationships
            .Select(relationship => new AzureInventoryResourceRelationshipReadModel
            {
                FromAzureResourceId = relationship.FromAzureResourceId,
                ToAzureResourceId = relationship.ToAzureResourceId,
                RelationshipType = relationship.RelationshipType,
                ProvenanceKind = relationship.ProvenanceKind,
                InferenceSource = relationship.InferenceSource,
            })
            .ToList();

        AzureInventorySnapshotDetailReadModel detail = new()
        {
            Resources = resources,
            Relationships = relationshipReadModels,
        };

        return AzureAiWorkloadIdentityBinder.BindAll(detail)
            .Select(binding => new AzureAiWorkloadIdentityBindingWrite
            {
                WorkloadAzureResourceId = binding.Workload.Resource.AzureResourceId,
                AiWorkloadKind = AzureAiWorkloadKindWireNames.FromKind(binding.Workload.Kind),
                HasIdentityBinding = binding.HasIdentityBinding,
                IdentityAzureResourceId = binding.IdentityNodeId,
                BindingProvenance = binding.BindingProvenance,
                EntraDirectGroupNodeIds = binding.EntraDirectGroupNodeIds,
            })
            .ToList();
    }
}
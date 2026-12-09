using ArchLucid.Core.InfraEvidence;
using ArchLucid.KnowledgeGraph;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

/// <summary>Resolves identity edges for tagged AI workloads (FND-186).</summary>
public static class AzureAiWorkloadIdentityBinder
{
    public static IReadOnlyList<AzureAiWorkloadIdentityBinding> BindAll(AzureInventorySnapshotDetailReadModel snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        IReadOnlyList<AzureAiWorkloadRecord> workloads = AzureAiWorkloadCatalog.List(snapshot);
        List<AzureAiWorkloadIdentityBinding> bindings = [];

        foreach (AzureAiWorkloadRecord workload in workloads)
        {
            bindings.Add(BindOne(workload, snapshot));
        }

        return bindings;
    }

    public static AzureAiWorkloadIdentityBinding BindOne(
        AzureAiWorkloadRecord workload,
        AzureInventorySnapshotDetailReadModel snapshot)
    {
        ArgumentNullException.ThrowIfNull(workload);
        ArgumentNullException.ThrowIfNull(snapshot);

        return BindOne(workload, snapshot.Relationships);
    }

    public static AzureAiWorkloadIdentityBinding BindOne(
        AzureAiWorkloadRecord workload,
        IReadOnlyList<AzureInventoryResourceRelationshipReadModel> relationships)
    {
        ArgumentNullException.ThrowIfNull(workload);
        ArgumentNullException.ThrowIfNull(relationships);

        string workloadArmId = workload.Resource.AzureResourceId;

        AzureInventoryResourceRelationshipReadModel? identityEdge = relationships
            .Where(relationship => relationship.RelationshipType.Equals(GraphEdgeTypes.UsesIdentity, StringComparison.OrdinalIgnoreCase)
                && relationship.FromAzureResourceId.Equals(workloadArmId, StringComparison.OrdinalIgnoreCase))
            .OrderBy(relationship => relationship.ToAzureResourceId, StringComparer.OrdinalIgnoreCase)
            .FirstOrDefault();

        if (identityEdge is not null)
        {
            AzureAiWorkloadIdentityBinding binding = new()
            {
                Workload = workload,
                HasIdentityBinding = true,
                IdentityNodeId = identityEdge.ToAzureResourceId,
                BindingProvenance = identityEdge.ProvenanceKind,
            };

            return AzureAiWorkloadIdentityEntraCompanionExpander.Apply(binding, relationships);
        }

        return new AzureAiWorkloadIdentityBinding
        {
            Workload = workload,
            HasIdentityBinding = false,
        };
    }
}
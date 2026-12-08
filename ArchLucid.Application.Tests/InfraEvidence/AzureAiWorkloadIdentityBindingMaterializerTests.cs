using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.KnowledgeGraph;
using ArchLucid.Persistence.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class AzureAiWorkloadIdentityBindingMaterializerTests
{
    [Fact]
    public void Materialize_emits_binding_row_for_classified_workload_with_identity_edge()
    {
        const string cognitiveArm =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.CognitiveServices/accounts/foundry1";

        const string identityArm =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.ManagedIdentity/userAssignedIdentities/agent";

        IReadOnlyList<AzureAiWorkloadIdentityBindingWrite> rows = AzureAiWorkloadIdentityBindingMaterializer.Materialize(
            [
                new AzureInventoryResourceRecord
                {
                    ResourceRowId = Guid.NewGuid(),
                    SnapshotId = Guid.NewGuid(),
                    TenantId = Guid.NewGuid(),
                    AzureResourceId = cognitiveArm,
                    ResourceType = "Microsoft.CognitiveServices/accounts",
                    CloudResourceId = Guid.NewGuid(),
                },
            ],
            [
                new AzureInventoryResourceRelationshipWrite
                {
                    FromAzureResourceId = cognitiveArm,
                    ToAzureResourceId = identityArm,
                    RelationshipType = GraphEdgeTypes.UsesIdentity,
                    ProvenanceKind = ProvenanceKind.ObservedFact,
                },
            ]);

        rows.Should().ContainSingle();
        AzureAiWorkloadIdentityBindingWrite row = rows.Single();
        row.WorkloadAzureResourceId.Should().Be(cognitiveArm);
        row.AiWorkloadKind.Should().Be(AzureAiWorkloadKindWireNames.CognitiveServicesAccount);
        row.HasIdentityBinding.Should().BeTrue();
        row.IdentityAzureResourceId.Should().Be(identityArm);
    }

    [Fact]
    public void Materialize_persists_entra_direct_group_node_ids_when_principal_identity_has_memberof_edges()
    {
        const string cognitiveArm =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.CognitiveServices/accounts/foundry1";

        const string principalId = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa";
        const string groupId = "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb";
        string principalNode = AzureInventoryPrincipalNodeId.Format(principalId);
        string groupNode = AzureInventoryPrincipalNodeId.Format(groupId);

        IReadOnlyList<AzureAiWorkloadIdentityBindingWrite> rows = AzureAiWorkloadIdentityBindingMaterializer.Materialize(
            [
                new AzureInventoryResourceRecord
                {
                    ResourceRowId = Guid.NewGuid(),
                    SnapshotId = Guid.NewGuid(),
                    TenantId = Guid.NewGuid(),
                    AzureResourceId = cognitiveArm,
                    ResourceType = "Microsoft.CognitiveServices/accounts",
                    CloudResourceId = Guid.NewGuid(),
                },
            ],
            [
                new AzureInventoryResourceRelationshipWrite
                {
                    FromAzureResourceId = cognitiveArm,
                    ToAzureResourceId = principalNode,
                    RelationshipType = GraphEdgeTypes.UsesIdentity,
                    ProvenanceKind = ProvenanceKind.ObservedFact,
                },
                new AzureInventoryResourceRelationshipWrite
                {
                    FromAzureResourceId = principalNode,
                    ToAzureResourceId = groupNode,
                    RelationshipType = GraphEdgeTypes.MemberOf,
                    ProvenanceKind = ProvenanceKind.ObservedFact,
                },
            ]);

        rows.Should().ContainSingle();
        rows.Single().EntraDirectGroupNodeIds.Should().ContainSingle().Which.Should().Be(groupNode);
    }
}
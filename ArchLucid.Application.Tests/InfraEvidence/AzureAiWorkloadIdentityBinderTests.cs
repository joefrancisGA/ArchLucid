using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.KnowledgeGraph;
using ArchLucid.Persistence.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class AzureAiWorkloadIdentityBinderTests
{
    private const string CognitiveArm =
        "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.CognitiveServices/accounts/foundry1";

    private const string ManagedIdentityArm =
        "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.ManagedIdentity/userAssignedIdentities/agent";

    [Fact]
    public void BindOne_returns_identity_when_uses_identity_edge_exists()
    {
        AzureInventorySnapshotDetailReadModel snapshot = BuildSnapshot(withIdentity: true);
        AzureAiWorkloadRecord workload = AzureAiWorkloadCatalog.List(snapshot).Single();

        AzureAiWorkloadIdentityBinding binding = AzureAiWorkloadIdentityBinder.BindOne(workload, snapshot);

        binding.HasIdentityBinding.Should().BeTrue();
        binding.IdentityNodeId.Should().Be(ManagedIdentityArm);
        binding.BindingProvenance.Should().Be(ProvenanceKind.ObservedFact);
    }

    [Fact]
    public void BindOne_includes_entra_direct_groups_when_companion_member_of_edges_exist()
    {
        const string principalId = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa";
        const string groupId = "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb";
        string principalNode = AzureInventoryPrincipalNodeId.Format(principalId);
        string groupNode = AzureInventoryPrincipalNodeId.Format(groupId);

        AzureInventorySnapshotDetailReadModel snapshot = BuildSnapshot(
            withIdentity: true,
            identityTarget: principalNode,
            extraRelationships:
            [
                new AzureInventoryResourceRelationshipReadModel
                {
                    FromAzureResourceId = principalNode,
                    ToAzureResourceId = groupNode,
                    RelationshipType = GraphEdgeTypes.MemberOf,
                    ProvenanceKind = ProvenanceKind.ObservedFact,
                },
            ]);

        AzureAiWorkloadRecord workload = AzureAiWorkloadCatalog.List(snapshot).Single();

        AzureAiWorkloadIdentityBinding binding = AzureAiWorkloadIdentityBinder.BindOne(workload, snapshot);

        binding.EntraDirectGroupNodeIds.Should().ContainSingle().Which.Should().Be(groupNode);
    }

    [Fact]
    public void BindOne_reports_insufficient_evidence_when_no_identity_edge()
    {
        AzureInventorySnapshotDetailReadModel snapshot = BuildSnapshot(withIdentity: false);
        AzureAiWorkloadRecord workload = AzureAiWorkloadCatalog.List(snapshot).Single();

        AzureAiWorkloadIdentityBinding binding = AzureAiWorkloadIdentityBinder.BindOne(workload, snapshot);

        binding.HasIdentityBinding.Should().BeFalse();
        binding.BindingProvenance.Should().BeNull();
    }

    private static AzureInventorySnapshotDetailReadModel BuildSnapshot(
        bool withIdentity,
        string? identityTarget = null,
        IReadOnlyList<AzureInventoryResourceRelationshipReadModel>? extraRelationships = null)
    {
        var relationships = new List<AzureInventoryResourceRelationshipReadModel>();

        if (withIdentity)
        {
            relationships.Add(new AzureInventoryResourceRelationshipReadModel
            {
                FromAzureResourceId = CognitiveArm,
                ToAzureResourceId = identityTarget ?? ManagedIdentityArm,
                RelationshipType = GraphEdgeTypes.UsesIdentity,
                ProvenanceKind = ProvenanceKind.ObservedFact,
            });
        }

        if (extraRelationships is not null)
        {
            relationships.AddRange(extraRelationships);
        }

        return new AzureInventorySnapshotDetailReadModel
        {
            Header = new AzureInventorySnapshotRecord
            {
                SnapshotId = Guid.NewGuid(),
                TenantId = Guid.NewGuid(),
            },
            Resources =
            [
                new AzureInventoryResourceRecord
                {
                    ResourceRowId = Guid.NewGuid(),
                    SnapshotId = Guid.NewGuid(),
                    TenantId = Guid.NewGuid(),
                    AzureResourceId = CognitiveArm,
                    ResourceType = "Microsoft.CognitiveServices/accounts",
                    CloudResourceId = Guid.NewGuid(),
                },
            ],
            Relationships = relationships,
        };
    }
}
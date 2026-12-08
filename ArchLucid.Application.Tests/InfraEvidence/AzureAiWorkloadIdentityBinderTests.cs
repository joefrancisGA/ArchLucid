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
    public void BindOne_reports_insufficient_evidence_when_no_identity_edge()
    {
        AzureInventorySnapshotDetailReadModel snapshot = BuildSnapshot(withIdentity: false);
        AzureAiWorkloadRecord workload = AzureAiWorkloadCatalog.List(snapshot).Single();

        AzureAiWorkloadIdentityBinding binding = AzureAiWorkloadIdentityBinder.BindOne(workload, snapshot);

        binding.HasIdentityBinding.Should().BeFalse();
        binding.BindingProvenance.Should().BeNull();
    }

    private static AzureInventorySnapshotDetailReadModel BuildSnapshot(bool withIdentity)
    {
        var relationships = new List<AzureInventoryResourceRelationshipReadModel>();

        if (withIdentity)
        {
            relationships.Add(new AzureInventoryResourceRelationshipReadModel
            {
                FromAzureResourceId = CognitiveArm,
                ToAzureResourceId = ManagedIdentityArm,
                RelationshipType = GraphEdgeTypes.UsesIdentity,
                ProvenanceKind = ProvenanceKind.ObservedFact,
            });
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
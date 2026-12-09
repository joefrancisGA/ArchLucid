using ArchLucid.Application.InfraEvidence;
using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.KnowledgeGraph;
using ArchLucid.Persistence.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class CloudResourceAiWorkloadExposureMapperTests
{
    private const string CognitiveArm =
        "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.CognitiveServices/accounts/foundry1";

    [Fact]
    public void TryMap_returns_null_for_non_ai_resource_type()
    {
        AzureInventoryResourceRecord row = new()
        {
            AzureResourceId = "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/sa1",
            ResourceType = "Microsoft.Storage/storageAccounts",
        };

        CloudResourceAiWorkloadExposureSection? section =
            CloudResourceAiWorkloadExposureMapper.TryMap(row, []);

        section.Should().BeNull();
    }

    [Fact]
    public void TryMap_classifies_workload_and_identity_binding()
    {
        AzureInventoryResourceRecord row = new()
        {
            AzureResourceId = CognitiveArm,
            ResourceType = "Microsoft.CognitiveServices/accounts",
        };

        List<AzureInventoryResourceRelationshipReadModel> relationships =
        [
            new()
            {
                RelationshipType = GraphEdgeTypes.UsesIdentity,
                FromAzureResourceId = CognitiveArm,
                ToAzureResourceId =
                    "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.ManagedIdentity/userAssignedIdentities/agent",
                ProvenanceKind = ProvenanceKind.ObservedFact,
            },
        ];

        CloudResourceAiWorkloadExposureSection section =
            CloudResourceAiWorkloadExposureMapper.TryMap(row, relationships)!;

        section.Should().NotBeNull();
        section.AiWorkloadKind.Should().Be(AzureAiWorkloadKindWireNames.CognitiveServicesAccount);
        section.HasIdentityBinding.Should().BeTrue();
        section.IdentityAzureResourceId.Should().Contain("userAssignedIdentities");
        section.IdentityBindingProvenance.Should().Be(nameof(ProvenanceKind.ObservedFact));
    }

    [Fact]
    public void TryMap_marks_insufficient_identity_when_uses_identity_edge_missing()
    {
        AzureInventoryResourceRecord row = new()
        {
            AzureResourceId = CognitiveArm,
            ResourceType = "Microsoft.CognitiveServices/accounts",
        };

        CloudResourceAiWorkloadExposureSection section =
            CloudResourceAiWorkloadExposureMapper.TryMap(row, [])!;

        section.HasIdentityBinding.Should().BeFalse();
        section.IdentityAzureResourceId.Should().BeNull();
    }
}
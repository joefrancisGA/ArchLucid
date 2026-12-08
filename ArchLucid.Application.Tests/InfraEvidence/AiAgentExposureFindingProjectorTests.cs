using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.KnowledgeGraph;
using ArchLucid.Persistence.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class AiAgentExposureFindingProjectorTests
{
    private const string CognitiveArm =
        "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.CognitiveServices/accounts/foundry1";

    private const string ManagedIdentityArm =
        "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.ManagedIdentity/userAssignedIdentities/agent";

    [Fact]
    public void ApplyToPrivilegePath_tags_metadata_and_augment_title()
    {
        AzureInventorySnapshotDetailReadModel snapshot = BuildSnapshot();
        PrivilegePathCandidate candidate = new()
        {
            Hops =
            [
                new PrivilegePathEdge
                {
                    FromNodeId = CognitiveArm,
                    ToNodeId = ManagedIdentityArm,
                    EdgeType = GraphEdgeTypes.UsesIdentity,
                    ProvenanceKind = ProvenanceKind.ObservedFact,
                },
            ],
        };

        Dictionary<string, string?> metadata = [];

        AiAgentExposureFindingProjector.ApplyToPrivilegePath(metadata, candidate, snapshot);

        metadata[SecureNowArchitectConstants.AiAgentExposureMetadataKey].Should().Be("true");
        metadata[SecureNowArchitectConstants.AiWorkloadAzureResourceIdMetadataKey].Should().Be(CognitiveArm);

        string title = AiAgentExposureFindingProjector.AugmentTitleWhenAiExposure(
            "Privilege path: example",
            metadata);

        title.Should().StartWith("AI agent exposure:");
    }

    private static AzureInventorySnapshotDetailReadModel BuildSnapshot() =>
        new()
        {
            Header = new AzureInventorySnapshotRecord { SnapshotId = Guid.NewGuid(), TenantId = Guid.NewGuid() },
            Resources =
            [
                new AzureInventoryResourceRecord
                {
                    AzureResourceId = CognitiveArm,
                    ResourceType = "Microsoft.CognitiveServices/accounts",
                },
                new AzureInventoryResourceRecord
                {
                    AzureResourceId = ManagedIdentityArm,
                    ResourceType = "Microsoft.ManagedIdentity/userAssignedIdentities",
                },
            ],
        };
}
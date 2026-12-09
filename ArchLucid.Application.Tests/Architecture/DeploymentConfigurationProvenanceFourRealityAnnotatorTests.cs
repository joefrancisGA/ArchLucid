using ArchLucid.Application.Architecture;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Core.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Architecture;

[Trait("Category", "Unit")]
public sealed class DeploymentConfigurationProvenanceFourRealityAnnotatorTests
{
    [Fact]
    public void Apply_flags_drift_when_observed_public_conflicts_with_terraform_private()
    {
        Guid cloudResourceId = Guid.NewGuid();
        Guid snapshotId = Guid.NewGuid();
        Guid resourceRowId = Guid.NewGuid();
        const string armId =
            "/subscriptions/00000000-0000-0000-0000-000000000001/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/sa1";

        string inventoryNodeId = $"inventory:{cloudResourceId:D}";
        DeploymentConfigurationProvenanceGraph graph = new()
        {
            DeclarationId = "decl-1",
            SourceFormat = "terraform-show-json",
            Nodes =
            [
                new ArchitectureLinkageNode
                {
                    Id = inventoryNodeId,
                    Type = ArchitectureLinkageKinds.DeploymentConfiguration.Nodes.InventoryCloudResource,
                    ReferenceId = armId,
                    Name = "sa1",
                    Metadata = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                    {
                        ["cloudResourceId"] = cloudResourceId.ToString("D"),
                    },
                },
            ],
        };

        AzureInventorySnapshotDetailReadModel inventory = new()
        {
            Header = new AzureInventorySnapshotRecord { SnapshotId = snapshotId },
            Resources =
            [
                new AzureInventoryResourceRecord
                {
                    ResourceRowId = resourceRowId,
                    SnapshotId = snapshotId,
                    CloudResourceId = cloudResourceId,
                    AzureResourceId = armId,
                    ResourceGroup = "rg",
                    ResourceType = "Microsoft.Storage/storageAccounts",
                },
            ],
            Properties =
            [
                new AzureInventoryResourcePropertyReadModel
                {
                    ResourceRowId = resourceRowId,
                    PropertyKey = "publicNetworkAccess",
                    PropertyValue = "Enabled",
                },
                new AzureInventoryResourcePropertyReadModel
                {
                    ResourceRowId = resourceRowId,
                    PropertyKey = "tf.public_network_access",
                    PropertyValue = "disabled",
                },
            ],
        };

        DeploymentConfigurationProvenanceGraph enriched =
            DeploymentConfigurationProvenanceFourRealityAnnotator.Apply(graph, inventory);

        enriched.LineageGaps.Should().Contain(g => g.StartsWith("four_reality_drift:", StringComparison.Ordinal));
        enriched.LineageGaps.Should().Contain("four_reality_drift_present");
        enriched.Nodes
            .Single(n => n.Id == inventoryNodeId)
            .Metadata["fourRealityDrift"]
            .Should()
            .Be("true");
    }
}
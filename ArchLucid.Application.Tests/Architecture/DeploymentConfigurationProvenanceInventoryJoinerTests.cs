using ArchLucid.Application.Architecture;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Core.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Architecture;

[Trait("Category", "Unit")]
public sealed class DeploymentConfigurationProvenanceInventoryJoinerTests
{
    [Fact]
    public void ApplyInventoryResources_links_observed_arm_node_to_inventory_row()
    {
        const string armId =
            "/subscriptions/00000000-0000-0000-0000-000000000001/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/sa1";
        Guid cloudResourceId = Guid.NewGuid();
        Guid snapshotId = Guid.NewGuid();

        DeploymentConfigurationProvenanceGraph graph = new()
        {
            DeclarationId = "decl-1",
            SourceFormat = "terraform-show-json",
            Nodes =
            [
                new ArchitectureLinkageNode
                {
                    Id = "arm:observed-1",
                    Type = ArchitectureLinkageKinds.DeploymentConfiguration.Nodes.ObservedRuntimeResource,
                    ReferenceId = armId,
                    Name = "sa1",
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
                    ResourceRowId = Guid.NewGuid(),
                    SnapshotId = snapshotId,
                    CloudResourceId = cloudResourceId,
                    AzureResourceId = armId,
                    ResourceGroup = "rg",
                    ResourceType = "Microsoft.Storage/storageAccounts",
                },
            ],
        };

        DeploymentConfigurationProvenanceGraph enriched =
            DeploymentConfigurationProvenanceInventoryJoiner.ApplyInventoryResources(graph, inventory);

        enriched.Nodes.Should().Contain(n =>
            n.Type == ArchitectureLinkageKinds.DeploymentConfiguration.Nodes.InventoryCloudResource
            && n.ReferenceId == armId);
        enriched.Edges.Should().Contain(e =>
            e.Type == ArchitectureLinkageKinds.DeploymentConfiguration.Edges.LinkedToInventory
            && e.FromNodeId == "arm:observed-1");
    }

    [Fact]
    public void ApplyInventoryResources_records_gap_when_inventory_detail_missing()
    {
        DeploymentConfigurationProvenanceGraph graph = new()
        {
            DeclarationId = "decl-2",
            SourceFormat = "terraform-show-json",
            Nodes =
            [
                new ArchitectureLinkageNode
                {
                    Id = "arm:observed-2",
                    Type = ArchitectureLinkageKinds.DeploymentConfiguration.Nodes.ObservedRuntimeResource,
                    ReferenceId = "/subscriptions/x/resourceGroups/rg/providers/Microsoft.Compute/virtualMachines/vm",
                    Name = "vm",
                },
            ],
        };

        DeploymentConfigurationProvenanceGraph enriched =
            DeploymentConfigurationProvenanceInventoryJoiner.ApplyInventoryResources(graph, null);

        enriched.LineageGaps.Should().Contain("inventory_snapshot_detail_absent");
    }
}
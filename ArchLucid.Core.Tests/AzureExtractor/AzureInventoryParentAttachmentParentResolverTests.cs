using ArchLucid.Contracts.Persistence.Graph;
using ArchLucid.Core.AzureExtractor;
using ArchLucid.KnowledgeGraph;

using FluentAssertions;

namespace ArchLucid.Core.Tests.AzureExtractor;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class AzureInventoryParentAttachmentParentResolverTests
{
    [Fact]
    public void Resolve_access_connector_reads_parent_and_external_target()
    {
        const string parentArmId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Synapse/workspaces/syn";
        const string externalTargetArmId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/stexternal";

        GraphNode connector = CreateNode(
            "connector-node",
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Synapse/workspaces/syn/managedPrivateEndpoints/mpe",
            "Microsoft.Synapse/workspaces/managedPrivateEndpoints");
        connector.Properties[InventoryDiagramParentAttachmentPropertyKeys.AccessConnectorParentArmId] = parentArmId;
        connector.Properties[InventoryDiagramParentAttachmentPropertyKeys.ExternalTargetArmId] = externalTargetArmId;

        GraphSnapshot graph = new()
        {
            GraphSnapshotId = Guid.NewGuid(),
            ContextSnapshotId = Guid.NewGuid(),
            RunId = Guid.Empty,
            CreatedUtc = DateTime.UtcNow,
            Nodes = [connector],
            Edges = [],
        };

        AzureInventoryParentAttachmentResolveResult result = AzureInventoryParentAttachmentParentResolver.Resolve(
            connector,
            graph,
            AzureInventoryParentAttachmentParentResolver.BuildPublicIpReferencingParentArmIdMap(graph.Nodes));

        result.ParentArmIds.Should().ContainSingle(id => id.Equals(parentArmId, StringComparison.OrdinalIgnoreCase));
        result.ExternalTargetArmId.Should().BeEquivalentTo(externalTargetArmId);
    }

    [Theory]
    [InlineData("virtualMachines/vm-app", "virtualMachines", true)]
    [InlineData("virtualMachineScaleSets/pool", "virtualMachineScaleSets", true)]
    [InlineData("virtualMachines/vm-app/extensions/agent", "virtualMachines/extensions", false)]
    public void Resolve_restore_point_collection_requires_a_protected_vm_or_scale_set(
        string sourceResourcePath,
        string sourceResourceType,
        bool hasProvenParent)
    {
        const string prefix = "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Compute/";
        string sourceArmId = prefix + sourceResourcePath;
        GraphNode restore = CreateNode("restore", prefix + "restorePointCollections/backup",
            "Microsoft.Compute/restorePointCollections");
        restore.Properties["source.id"] = sourceArmId;
        GraphNode candidate = CreateNode("source", sourceArmId, "Microsoft.Compute/" + sourceResourceType);
        GraphSnapshot graph = new() { Nodes = [restore, candidate] };

        AzureInventoryParentAttachmentResolveResult result = AzureInventoryParentAttachmentParentResolver.Resolve(
            restore, graph, AzureInventoryParentAttachmentParentResolver.BuildPublicIpReferencingParentArmIdMap(graph.Nodes));

        Assert.Equal(hasProvenParent, result.HasProvenParent);
        if (hasProvenParent)
        {
            Assert.Equal(sourceArmId, Assert.Single(result.ParentArmIds), ignoreCase: true);
        }
        else
        {
            Assert.Empty(result.ParentArmIds);
        }
    }

    private static GraphNode CreateNode(string nodeId, string armId, string armType)
    {
        return new GraphNode
        {
            NodeId = nodeId,
            NodeType = GraphNodeTypes.TopologyResource,
            Label = armId,
            Properties = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["arm.id"] = armId,
                ["arm.type"] = armType,
            },
        };
    }
}

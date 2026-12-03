using ArchLucid.ArtifactSynthesis.Compilers;
using ArchLucid.ArtifactSynthesis.Models;
using ArchLucid.Contracts.Persistence.Graph;
using FluentAssertions;

namespace ArchLucid.ArtifactSynthesis.Tests;

[Trait("Category", "Unit")]
public sealed class ExecutiveVnetSummaryBuilderTests
{
    [Fact]
    public void ApplyExecutiveVnetLabels_counts_subnet_when_parent_derived_from_arm_id()
    {
        GraphNode vnet = Node(
            "vnet-1",
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/virtualNetworks/core-vnet",
            "Microsoft.Network/virtualNetworks");
        GraphNode subnet = Node(
            "subnet-1",
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/virtualNetworks/core-vnet/subnets/app",
            "Microsoft.Network/virtualNetworks/subnets");

        DiagramAst ast = new()
        {
            Nodes =
            [
                new DiagramNode
                {
                    SeedNodeId = "vnet-1",
                    NodeId = "vnet-1",
                    Label = "core-vnet",
                    NodeType = "VirtualNetwork",
                },
            ],
        };

        GraphSnapshot graph = new() { Nodes = [vnet, subnet] };

        ExecutiveVnetSummaryBuilder.ApplyExecutiveVnetLabels(ast, graph, [vnet, subnet]);

        ast.Nodes[0].Label.Should().Contain("1 subnet");
    }

    [Fact]
    public void ApplyExecutiveVnetLabels_keeps_each_network_subnet_count_separate()
    {
        const string vnetType = "Microsoft.Network/virtualNetworks";
        const string subnetType = "Microsoft.Network/virtualNetworks/subnets";
        const string eastId = "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/virtualNetworks/east";
        const string westId = "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/virtualNetworks/west";

        GraphNode east = Node("graph-east", eastId, vnetType);
        GraphNode west = Node("graph-west", westId, vnetType);
        GraphSnapshot graph = new()
        {
            Nodes =
            [
                east,
                west,
                Node("east-sub-a", eastId + "/subnets/a", subnetType),
                Node("west-sub-a", westId + "/subnets/a", subnetType),
                Node("west-sub-b", westId + "/subnets/b", subnetType),
            ],
        };
        DiagramAst ast = new()
        {
            Nodes =
            [
                new DiagramNode { NodeId = "east", SeedNodeId = east.NodeId, Label = "East" },
                new DiagramNode { NodeId = "west", SeedNodeId = west.NodeId, Label = "West" },
            ],
        };

        ExecutiveVnetSummaryBuilder.ApplyExecutiveVnetLabels(ast, graph, graph.Nodes);

        ast.Nodes.Single(node => node.NodeId == "east").Label.Should().Be("East · 1 subnet");
        ast.Nodes.Single(node => node.NodeId == "west").Label.Should().Be("West · 2 subnets");
    }

    private static GraphNode Node(string nodeId, string armId, string armType) => new()
    {
        NodeId = nodeId,
        Label = nodeId,
        Properties = new Dictionary<string, string>
        {
            ["arm.id"] = armId,
            ["arm.type"] = armType,
        },
    };
}

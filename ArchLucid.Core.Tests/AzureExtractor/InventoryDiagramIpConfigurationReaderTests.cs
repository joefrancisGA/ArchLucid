using ArchLucid.Contracts.Persistence.Graph;
using ArchLucid.Core.AzureExtractor;

namespace ArchLucid.Core.Tests.AzureExtractor;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class InventoryDiagramIpConfigurationReaderTests
{
    private const string NicArmId =
        "/subscriptions/sub/resourcegroups/rg/providers/microsoft.network/networkinterfaces/nic";
    private const string ExampleIpAddress = "192.0.2.10";
    private const string MixedConfigurations = """
        [null, {"properties":{"privateIPAddress":"192.0.2.10"}}, null]
        """;

    [Fact]
    public void Route_next_hop_still_resolves_from_a_valid_configuration_after_an_empty_entry()
    {
        GraphNode nic = BuildNic(MixedConfigurations);
        AzureInventoryRouteTableRoute route = new()
        {
            NextHopType = "VirtualAppliance",
            NextHopIpAddress = ExampleIpAddress,
        };

        Assert.Equal(NicArmId, AzureInventoryRouteTableNextHopResolver.Resolve(route, [nic]));
    }

    [Fact]
    public void Route_next_hop_does_not_resolve_from_an_empty_configuration()
    {
        GraphNode nic = BuildNic("[null]");
        AzureInventoryRouteTableRoute route = new()
        {
            NextHopType = "VirtualAppliance",
            NextHopIpAddress = ExampleIpAddress,
        };

        Assert.Null(AzureInventoryRouteTableNextHopResolver.Resolve(route, [nic]));
    }

    [Fact]
    public void Endpoint_address_collection_skips_empty_entries_and_retains_the_known_address()
    {
        GraphNode nic = BuildNic(MixedConfigurations);
        GraphSnapshot graph = new() { Nodes = [nic] };

        InventoryDiagramDataFlowNsgEndpointAddressResolver.EndpointAddressSet addresses =
            InventoryDiagramDataFlowNsgEndpointAddressResolver.Resolve(graph, nic, peerNode: null);

        Assert.Equal(ExampleIpAddress, Assert.Single(addresses.IpAddresses));
        Assert.Empty(addresses.CidrPrefixes);
    }

    [Fact]
    public void Endpoint_address_collection_does_not_invent_an_address_from_an_empty_configuration()
    {
        GraphNode nic = BuildNic("[null]");
        GraphSnapshot graph = new() { Nodes = [nic] };

        InventoryDiagramDataFlowNsgEndpointAddressResolver.EndpointAddressSet addresses =
            InventoryDiagramDataFlowNsgEndpointAddressResolver.Resolve(graph, nic, peerNode: null);

        Assert.Empty(addresses.IpAddresses);
        Assert.Empty(addresses.CidrPrefixes);
    }

    private static GraphNode BuildNic(string configurations) =>
        new()
        {
            NodeId = "nic",
            NodeType = "Microsoft.Network/networkInterfaces",
            SourceId = NicArmId,
            Properties = new Dictionary<string, string>
            {
                ["ipConfigurations"] = configurations,
            },
        };
}

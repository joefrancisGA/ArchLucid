using ArchLucid.Contracts.Persistence.Graph;
using ArchLucid.Core.AzureExtractor;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.KnowledgeGraph;

using FluentAssertions;

namespace ArchLucid.Core.Tests.AzureExtractor;

[Trait("Category", "Unit")]
public sealed class AzureInventoryRouteTableNextHopResolverGatewayTests
{
  private const string GatewayArmId =
    "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/virtualNetworkGateways/vpn1";

  [Fact]
  public void Resolve_returns_singleton_virtual_network_gateway_when_next_hop_type_without_arm_id()
  {
    AzureInventoryRouteTableRoute route = new()
    {
      AddressPrefix = "0.0.0.0/0",
      NextHopType = "VirtualNetworkGateway",
    };
    GraphNode gateway = new()
    {
      NodeId = "gw-1",
      NodeType = GraphNodeTypes.TopologyResource,
      SourceId = GatewayArmId,
      Properties = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
      {
        ["arm.id"] = GatewayArmId,
        ["arm.type"] = "Microsoft.Network/virtualNetworkGateways",
      },
    };

    string? resolved = AzureInventoryRouteTableNextHopResolver.Resolve(route, [gateway]);

    resolved.Should().Be(ArmResourceIdNormalizer.Normalize(GatewayArmId));
  }
}
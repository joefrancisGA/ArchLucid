using System.Text.Json;

using ArchLucid.Core.AzureExtractor;

using FluentAssertions;

namespace ArchLucid.Integrations.AzureExtractor.Tests;

[Trait("Category", "Unit")]
public sealed class InventoryFloorFnd191CollectorCompanionOracleTests
{
    [Fact]
    public void Floor_oracle_required_companions_emit_association_types_from_minimal_resources()
    {
        Fnd191Oracle oracle = LoadOracle();

        HashSet<string> emittedAssociationTypes = new(StringComparer.OrdinalIgnoreCase);

        emittedAssociationTypes.UnionWith(BuildPrivateEndpointFloorAssociations());
        emittedAssociationTypes.UnionWith(BuildAppServiceFloorAssociations());
        emittedAssociationTypes.UnionWith(BuildFirewallRoutedSubnetFloorAssociations());

        foreach (string requiredType in oracle.RequiredAssociationTypes)
        {
            emittedAssociationTypes.Should().Contain(requiredType, $"companion association '{requiredType}'");
        }
    }

    private static IReadOnlyCollection<string> BuildPrivateEndpointFloorAssociations()
    {
        const string subnetId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/virtualNetworks/vnet1/subnets/default";
        const string targetId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/sa1";

        HostedAzureArmResourceRecord privateEndpoint = new(
            ResourceType: "Microsoft.Network/privateEndpoints",
            ResourceId: "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/privateEndpoints/pe1",
            Name: "pe1",
            Location: "eastus",
            Sku: null,
            Tags: null,
            Properties: new Dictionary<string, object?>
            {
                ["subnet.id"] = subnetId,
                ["privateLinkServiceId[0]"] = targetId,
            });

        return HostedAzureInventoryNetworkAssociationBuilder.Build([privateEndpoint])
            .Select(row => row.AssociationType)
            .ToList();
    }

    private static IReadOnlyCollection<string> BuildAppServiceFloorAssociations()
    {
        const string siteId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Web/sites/app1";
        const string subnetId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/virtualNetworks/vnet1/subnets/integration";

        HostedAzureArmResourceRecord site = new(
            ResourceType: "Microsoft.Web/sites",
            ResourceId: siteId,
            Name: "app1",
            Location: "eastus",
            Sku: null,
            Tags: null,
            Properties: new Dictionary<string, object?> { ["virtualNetworkSubnetId"] = subnetId });

        return HostedAzureInventoryNetworkAssociationBuilder.Build([site])
            .Select(row => row.AssociationType)
            .ToList();
    }

    private static IReadOnlyCollection<string> BuildFirewallRoutedSubnetFloorAssociations()
    {
        const string firewallId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/azureFirewalls/fw01";
        const string routeTableId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/routeTables/rt01";
        const string vnetId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/virtualNetworks/vnet1";
        const string appSubnetId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/virtualNetworks/vnet1/subnets/app";

        const string routesJson =
            """
            [
              {
                "name": "default",
                "properties": {
                  "addressPrefix": "0.0.0.0/0",
                  "nextHopType": "VirtualAppliance",
                  "nextHopIpAddress": "10.0.1.4"
                }
              }
            ]
            """;

        const string ipConfigurationsJson =
            """
            [
              {
                "name": "fw-ipconfig",
                "properties": {
                  "privateIPAddress": "10.0.1.4",
                  "subnet": {
                    "id": "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/virtualNetworks/vnet1/subnets/AzureFirewallSubnet"
                  }
                }
              }
            ]
            """;

        const string subnetsJson =
            $$"""
            [
              {
                "name": "app",
                "id": "{{appSubnetId}}",
                "properties": {
                  "routeTable": { "id": "{{routeTableId}}" }
                }
              }
            ]
            """;

        HostedAzureArmResourceRecord firewall = new(
            ResourceType: "Microsoft.Network/azureFirewalls",
            ResourceId: firewallId,
            Name: "fw01",
            Location: "eastus",
            Sku: null,
            Tags: null,
            Properties: new Dictionary<string, object?> { ["ipConfigurations"] = ipConfigurationsJson });

        HostedAzureArmResourceRecord vnet = new(
            ResourceType: "Microsoft.Network/virtualNetworks",
            ResourceId: vnetId,
            Name: "vnet1",
            Location: "eastus",
            Sku: null,
            Tags: null,
            Properties: new Dictionary<string, object?> { ["subnets"] = subnetsJson });

        HostedAzureArmResourceRecord routeTable = new(
            ResourceType: "Microsoft.Network/routeTables",
            ResourceId: routeTableId,
            Name: "rt01",
            Location: "eastus",
            Sku: null,
            Tags: null,
            Properties: new Dictionary<string, object?> { ["routes"] = routesJson });

        return HostedAzureInventoryNetworkAssociationBuilder.Build([firewall, vnet, routeTable])
            .Select(row => row.AssociationType)
            .ToList();
    }

    private static Fnd191Oracle LoadOracle()
    {
        string json =
            InventoryFloorAssuranceFixtureReader.ReadText(
                "inventory-floor",
                "fnd191-collector-companion-oracle.json");

        using JsonDocument document = JsonDocument.Parse(json);
        JsonElement root = document.RootElement;

        List<string> required = [];

        foreach (JsonElement typeElement in root.GetProperty("requiredAssociationTypes").EnumerateArray())
        {
            string? type = typeElement.GetString();

            if (!string.IsNullOrWhiteSpace(type))
            {
                required.Add(type.Trim());
            }
        }

        return new Fnd191Oracle(required);
    }

    private sealed record Fnd191Oracle(IReadOnlyList<string> RequiredAssociationTypes);
}
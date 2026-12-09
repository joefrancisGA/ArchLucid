using Xunit;

namespace ArchLucid.Integrations.AzureExtractor.Tests;

[Trait("Category", "Unit")]
public sealed class HostedAzureArmListDocumentCompletenessEvaluatorTests
{
    [Fact]
    public void NeedsReaderGet_returns_true_when_properties_are_missing()
    {
        const string json = """
            { "id": "/subscriptions/00000000-0000-0000-0000-000000000001/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/sa1", "type": "Microsoft.Storage/storageAccounts" }
            """;

        Assert.True(HostedAzureArmListDocumentCompletenessEvaluator.NeedsReaderGet(json));
    }

    [Fact]
    public void NeedsReaderGet_returns_true_when_properties_only_contain_provisioning_state()
    {
        const string json = """
            { "id": "/subscriptions/00000000-0000-0000-0000-000000000001/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/sa1", "type": "Microsoft.Storage/storageAccounts", "properties": { "provisioningState": "Succeeded" } }
            """;

        Assert.True(HostedAzureArmListDocumentCompletenessEvaluator.NeedsReaderGet(json));
    }

    [Fact]
    public void NeedsReaderGet_returns_true_when_properties_only_contain_status_fields()
    {
        const string json = """
            { "properties": { "provisioningState": "Succeeded", "state": "Ready", "status": "Active" } }
            """;

        Assert.True(HostedAzureArmListDocumentCompletenessEvaluator.NeedsReaderGet(json));
    }

    [Fact]
    public void NeedsReaderGet_returns_true_when_properties_contain_only_trivial_nested_objects()
    {
        const string json = """
            { "properties": { "provisioningState": "Succeeded", "networkAcls": {}, "routingPreference": { } } }
            """;

        Assert.True(HostedAzureArmListDocumentCompletenessEvaluator.NeedsReaderGet(json));
    }

    [Fact]
    public void NeedsReaderGet_returns_false_when_properties_include_non_provisioning_fields()
    {
        const string json = """
            { "id": "/subscriptions/00000000-0000-0000-0000-000000000001/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/sa1", "type": "Microsoft.Storage/storageAccounts", "properties": { "provisioningState": "Succeeded", "supportsHttpsTrafficOnly": true } }
            """;

        Assert.False(HostedAzureArmListDocumentCompletenessEvaluator.NeedsReaderGet(json));
    }

    [Fact]
    public void NeedsReaderGet_returns_true_when_route_table_routes_lack_next_hop_metadata()
    {
        const string json = """
            {
              "type": "Microsoft.Network/routeTables",
              "properties": {
                "provisioningState": "Succeeded",
                "routes": [
                  {
                    "name": "to-firewall",
                    "properties": { "addressPrefix": "0.0.0.0/0" }
                  }
                ]
              }
            }
            """;

        Assert.True(
            HostedAzureArmListDocumentCompletenessEvaluator.NeedsReaderGet(
                json,
                "Microsoft.Network/routeTables"));
    }

    [Fact]
    public void NeedsReaderGet_returns_false_when_route_table_routes_include_virtual_appliance_hop()
    {
        const string json = """
            {
              "type": "Microsoft.Network/routeTables",
              "properties": {
                "provisioningState": "Succeeded",
                "routes": [
                  {
                    "name": "to-firewall",
                    "properties": {
                      "addressPrefix": "0.0.0.0/0",
                      "nextHopType": "VirtualAppliance",
                      "nextHopIpAddress": "10.0.1.4"
                    }
                  }
                ]
              }
            }
            """;

        Assert.False(
            HostedAzureArmListDocumentCompletenessEvaluator.NeedsReaderGet(
                json,
                "Microsoft.Network/routeTables"));
    }

    [Fact]
    public void NeedsReaderGet_returns_true_when_virtual_network_subnets_lack_address_prefix()
    {
        const string json = """
            {
              "type": "Microsoft.Network/virtualNetworks",
              "properties": {
                "provisioningState": "Succeeded",
                "subnets": [
                  {
                    "name": "app",
                    "properties": { "provisioningState": "Succeeded" }
                  }
                ]
              }
            }
            """;

        Assert.True(
            HostedAzureArmListDocumentCompletenessEvaluator.NeedsReaderGet(
                json,
                "Microsoft.Network/virtualNetworks"));
    }

    [Fact]
    public void NeedsReaderGet_returns_true_when_sql_server_rules_lack_subnet_id()
    {
        const string json = """
            {
              "type": "Microsoft.Sql/servers",
              "properties": {
                "provisioningState": "Succeeded",
                "virtualNetworkRules": [
                  {
                    "name": "vnet-rule",
                    "properties": { "ignoreMissingVnetServiceEndpoint": false }
                  }
                ]
              }
            }
            """;

        Assert.True(
            HostedAzureArmListDocumentCompletenessEvaluator.NeedsReaderGet(
                json,
                "Microsoft.Sql/servers"));
    }
}
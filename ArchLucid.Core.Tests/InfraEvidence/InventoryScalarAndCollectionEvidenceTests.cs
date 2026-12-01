using System.Text.Json;

using ArchLucid.Core.InfraEvidence;

namespace ArchLucid.Core.Tests.InfraEvidence;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class InventoryScalarAndCollectionEvidenceTests
{
    private const string VnetArmId =
        "/subscriptions/sample/resourceGroups/sample/providers/Microsoft.Network/virtualNetworks/sample";

    [Theory]
    [InlineData("false", AzureInventoryStorageSharedKeyAccessState.Disabled)]
    [InlineData(" false ", AzureInventoryStorageSharedKeyAccessState.Disabled)]
    [InlineData(" DISABLED ", AzureInventoryStorageSharedKeyAccessState.Disabled)]
    [InlineData(" True ", AzureInventoryStorageSharedKeyAccessState.Enabled)]
    [InlineData(" ENABLED ", AzureInventoryStorageSharedKeyAccessState.Enabled)]
    [InlineData("  ", AzureInventoryStorageSharedKeyAccessState.AllowedPlatformDefault)]
    [InlineData("not captured", AzureInventoryStorageSharedKeyAccessState.AllowedPlatformDefault)]
    public void Shared_key_resolver_preserves_the_state_of_trimmed_inventory_values(
        string value, AzureInventoryStorageSharedKeyAccessState expected)
    {
        Dictionary<string, string> properties = new()
        {
            [AzureInventoryStorageSharedKeyAccessResolver.AllowSharedKeyAccessPropertyKey] = value,
        };

        Assert.Equal(expected, AzureInventoryStorageSharedKeyAccessResolver.Resolve(properties));
    }

    [Theory]
    [InlineData("[]")]
    [InlineData("[ ]")]
    [InlineData("""{"dnsServers":[]}""")]
    public void Empty_flat_dns_collection_is_not_a_custom_resolver(string dnsServers)
    {
        Assert.False(BuildDnsIndex(dnsServers).VnetUsesCustomDns(VnetArmId));
        Assert.False(BuildDnsIndex(JsonSerializer.Serialize(dnsServers)).VnetUsesCustomDns(VnetArmId));
    }

    [Fact]
    public void Empty_flat_dns_collection_does_not_erase_other_resolver_evidence()
    {
        Assert.True(BuildDnsIndex("[]", "192.0.2.53").VnetUsesCustomDns(VnetArmId));
    }

    private static AzureInventoryVnetCustomDnsIndex BuildDnsIndex(string flatValue, string? indexedValue = null)
    {
        Dictionary<string, string> properties = new()
        {
            ["dhcpOptions.dnsServers"] = flatValue,
        };

        if (indexedValue is not null)
            properties["dhcpOptions.dnsServers.0"] = indexedValue;

        return AzureInventoryVnetCustomDnsIndex.Build(
            [
                new AzureInventoryVnetCustomDnsResourceProperties
                {
                    AzureResourceId = VnetArmId,
                    ResourceType = "Microsoft.Network/virtualNetworks",
                    Properties = properties,
                },
            ]);
    }
}

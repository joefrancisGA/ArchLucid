using Xunit;

namespace ArchLucid.Integrations.AzureExtractor.Tests;

[Trait("Category", "Unit")]
public sealed class HostedAzureArmResourceRecordMergerTests
{
    [Fact]
    public void MergeByResourceId_coalesces_overlapping_index_records_before_applying_typed_properties()
    {
        const string id = "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/networkInterfaces/nic";
        HostedAzureArmResourceRecord first = new(
            "Microsoft.Network/networkInterfaces", id, "index-name", "eastus", null, null,
            new Dictionary<string, object?> { ["first"] = 1, ["shared"] = "index" });
        HostedAzureArmResourceRecord overlap = first with
        {
            ResourceId = id.ToUpperInvariant(),
            Properties = new Dictionary<string, object?> { ["second"] = 2 },
        };
        HostedAzureArmResourceRecord enriched = first with
        {
            Name = "typed-name",
            Properties = new Dictionary<string, object?> { ["SHARED"] = "typed" },
        };

        HostedAzureArmResourceRecord result = Assert.Single(
            HostedAzureArmResourceRecordMerger.MergeByResourceId([first, overlap], [enriched]));

        Assert.Equal(id, result.ResourceId);
        Assert.Equal("index-name", result.Name);
        Assert.Equal(1, result.Properties["first"]);
        Assert.Equal(2, result.Properties["second"]);
        Assert.Equal("typed", result.Properties["shared"]);
    }
}

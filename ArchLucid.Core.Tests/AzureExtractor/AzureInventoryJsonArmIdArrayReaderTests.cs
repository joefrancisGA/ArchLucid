using ArchLucid.Core.AzureExtractor;

using FluentAssertions;

namespace ArchLucid.Core.Tests.AzureExtractor;

[Trait("Category", "Unit")]
public sealed class AzureInventoryJsonArmIdArrayReaderTests
{
    [Fact]
    public void ReadArmIds_parses_object_id_entries()
    {
        const string subnet =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/virtualNetworks/vnet1/subnets/default";
        string json = $$"""[ { "id": "{{subnet}}" } ]""";

        IReadOnlyList<string> armIds = AzureInventoryJsonArmIdArrayReader.ReadArmIds(json).ToArray();

        armIds.Should().ContainSingle().Which.Should().Be(subnet);
    }
}
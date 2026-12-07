using ArchLucid.Core.AzureExtractor;

using FluentAssertions;

namespace ArchLucid.Core.Tests.AzureExtractor;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class AzureInventoryPrivateEndpointConnectionIdsReaderTests
{
    [Fact]
    public void ReadPrivateEndpointArmIds_reads_nested_private_endpoint_reference()
    {
        const string json = """
            [
              {
                "id": "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/st/privateEndpointConnections/pe1",
                "properties": {
                  "privateEndpoint": {
                    "id": "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/privateEndpoints/pe-storage"
                  }
                }
              }
            ]
            """;

        AzureInventoryPrivateEndpointConnectionIdsReader.ReadPrivateEndpointArmIds(json)
            .Should()
            .ContainSingle()
            .Which.Should()
            .EndWith("/privateEndpoints/pe-storage");
    }
}
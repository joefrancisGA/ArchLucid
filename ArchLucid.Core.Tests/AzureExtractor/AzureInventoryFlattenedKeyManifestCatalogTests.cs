using ArchLucid.Core.AzureExtractor;

using FluentAssertions;

namespace ArchLucid.Core.Tests.AzureExtractor;

[Trait("Category", "Unit")]
public sealed class AzureInventoryFlattenedKeyManifestCatalogTests
{
    [Fact]
    public void IsPromisedKey_accepts_indexed_private_link_keys_when_base_key_is_promised()
    {
        Dictionary<string, HashSet<string>> index = new(StringComparer.OrdinalIgnoreCase)
        {
            ["Microsoft.Network/privateEndpoints"] = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "privateLinkServiceId",
            },
        };

        AzureInventoryFlattenedKeyManifestCatalog.IsPromisedKey(
                "Microsoft.Network/privateEndpoints",
                "privateLinkServiceId[2]",
                index)
            .Should()
            .BeTrue();
    }
}
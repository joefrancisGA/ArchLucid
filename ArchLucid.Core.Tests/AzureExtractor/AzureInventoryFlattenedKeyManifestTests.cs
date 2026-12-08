using ArchLucid.Core.AzureExtractor;

using FluentAssertions;

namespace ArchLucid.Core.Tests.AzureExtractor;

[Trait("Category", "Unit")]
public sealed class AzureInventoryFlattenedKeyManifestTests
{
    [Fact]
    public void FindMissingPromisedKeys_reports_absent_keys_case_insensitively()
    {
        AzureInventoryFlattenedKeyManifestEntry entry = new()
        {
            ResourceType = "Microsoft.Storage/storageAccounts",
            PromisedKeys = ["minimumTlsVersion", "isHnsEnabled"],
        };

        Dictionary<string, string> properties = new(StringComparer.OrdinalIgnoreCase)
        {
            ["isHnsEnabled"] = "True",
        };

        IReadOnlyList<string> missing = AzureInventoryFlattenedKeyManifest.FindMissingPromisedKeys(entry, properties);

        missing.Should().ContainSingle().Which.Should().Be("minimumTlsVersion");
    }
}
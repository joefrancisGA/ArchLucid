using ArchLucid.Core.AzureExtractor;

using Xunit;

namespace ArchLucid.Core.Tests.AzureExtractor;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class AzureInventoryForensicArmResourceDocumentSpillPathsTests
{
    [Fact]
    public void BuildEntryPath_is_deterministic_and_lowercase_hash()
    {
        const string resourceId =
            "/subscriptions/11111111-1111-1111-1111-111111111111/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/sa1";

        string first = AzureInventoryForensicArmResourceDocumentSpillPaths.BuildEntryPath(resourceId);
        string second = AzureInventoryForensicArmResourceDocumentSpillPaths.BuildEntryPath(resourceId.ToUpperInvariant());

        Assert.StartsWith("arm-resource-documents/spill/", first, StringComparison.Ordinal);
        Assert.EndsWith(".json", first, StringComparison.Ordinal);
        Assert.Equal(first, second);
    }
}
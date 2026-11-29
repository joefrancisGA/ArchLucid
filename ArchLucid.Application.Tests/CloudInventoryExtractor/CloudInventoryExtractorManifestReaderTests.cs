using System.IO.Compression;

using ArchLucid.Application.CloudInventoryExtractor;
using ArchLucid.Contracts.Common;

namespace ArchLucid.Application.Tests.CloudInventoryExtractor;

[Trait("Category", "Unit")]
public sealed class CloudInventoryExtractorManifestReaderTests
{
    [Fact]
    public void Wrong_manifest_field_type_returns_diagnostic_without_throwing()
    {
        using MemoryStream zip = WithManifest("""
            {"schemaVersion":1,"cloudProvider":"Aws","accountId":"example","collectionTimestamp":"2026-10-22T22:24:48Z","switchesUsed":{}}
            """);

        (CloudInventoryExtractorNormalizedManifest? manifest, string? error) =
            CloudInventoryExtractorManifestReader.TryReadNormalizedFromZip(zip, CloudProvider.Aws);

        Assert.Null(manifest);
        Assert.Contains("manifest.json", Assert.IsType<string>(error), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(CloudProvider.Aws, "accountId")]
    [InlineData(CloudProvider.Gcp, "projectId")]
    public void Valid_provider_manifests_still_normalize(CloudProvider provider, string scopeProperty)
    {
        using MemoryStream zip = WithManifest($$"""
            {"schemaVersion":1,"cloudProvider":"{{provider}}","{{scopeProperty}}":"example","collectionTimestamp":"2026-10-22T22:24:48Z","switchesUsed":["cost"]}
            """);

        (CloudInventoryExtractorNormalizedManifest? manifest, string? error) =
            CloudInventoryExtractorManifestReader.TryReadNormalizedFromZip(zip, provider);

        Assert.Null(error);
        Assert.NotNull(manifest);
        Assert.Equal(provider, manifest.CloudProvider);
        Assert.Equal("example", manifest.ScopeId);
        Assert.Equal(new[] { "cost" }, manifest.SwitchesUsed);
    }

    private static MemoryStream WithManifest(string json)
    {
        MemoryStream stream = new();
        using (ZipArchive zip = new(stream, ZipArchiveMode.Create, leaveOpen: true))
        using (StreamWriter writer = new(zip.CreateEntry("manifest.json").Open()))
        {
            writer.Write(json);
        }

        stream.Position = 0;
        return stream;
    }
}

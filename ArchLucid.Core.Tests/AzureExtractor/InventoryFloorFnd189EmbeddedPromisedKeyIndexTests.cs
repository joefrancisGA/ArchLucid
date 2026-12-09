using System.Text.Json;

using ArchLucid.Core.AzureExtractor;

using FluentAssertions;

namespace ArchLucid.Core.Tests.AzureExtractor;

[Trait("Category", "Unit")]
public sealed class InventoryFloorFnd189EmbeddedPromisedKeyIndexTests
{
    [Fact]
    public void Embedded_index_loads_twelve_strict_manifest_resource_types()
    {
        IReadOnlyDictionary<string, HashSet<string>> index =
            AzureInventoryFlattenedKeyManifestEmbeddedPromisedKeyIndex.PromisedKeysByResourceType;

        index.Keys.Should().HaveCountGreaterThanOrEqualTo(12);
        index.Should().ContainKey("Microsoft.Storage/storageAccounts");
    }

    [Fact]
    public void Embedded_index_bytes_match_assurance_inventory_floor_copy()
    {
        string assuranceJson = File.ReadAllText(
            Path.Combine(LocateInventoryFloorFolder(), "fnd189-promised-key-index.json"));

        string embeddedOnDiskJson = File.ReadAllText(
            LocateCoreEmbeddedIndexPath());

        NormalizeJson(assuranceJson).Should().Be(NormalizeJson(embeddedOnDiskJson));
    }

    private static string LocateInventoryFloorFolder()
    {
        const string relativeFolder = "tests/assurance/inventory-floor";

        for (DirectoryInfo? directory = new(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            string candidate = Path.Combine(directory.FullName, relativeFolder);

            if (Directory.Exists(candidate))
            {
                return candidate;
            }
        }

        throw new DirectoryNotFoundException($"Folder '{relativeFolder}' was not found.");
    }

    private static string LocateCoreEmbeddedIndexPath()
    {
        const string relativePath = "ArchLucid.Core/AzureExtractor/InventoryFloor/fnd189-promised-key-index.json";

        for (DirectoryInfo? directory = new(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            string candidate = Path.Combine(directory.FullName, relativePath);

            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        throw new FileNotFoundException($"File '{relativePath}' was not found.");
    }

    private static string NormalizeJson(string json)
    {
        using JsonDocument document = JsonDocument.Parse(json);
        return JsonSerializer.Serialize(document.RootElement);
    }
}
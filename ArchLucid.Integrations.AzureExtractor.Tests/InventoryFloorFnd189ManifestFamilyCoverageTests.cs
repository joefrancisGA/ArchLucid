using ArchLucid.Core.AzureExtractor;

using FluentAssertions;

namespace ArchLucid.Integrations.AzureExtractor.Tests;

[Trait("Category", "Unit")]
public sealed class InventoryFloorFnd189ManifestFamilyCoverageTests
{
    [Fact]
    public void Each_manifest_resource_type_has_at_least_one_registered_read()
    {
        IReadOnlyList<string> manifestFilenames = InventoryFloorAssuranceFixtureReader.ListInventoryFloorManifestFilenames();
        List<AzureInventoryFlattenedKeyManifest> manifests = [];

        foreach (string manifestFilename in manifestFilenames)
        {
            string manifestJson = InventoryFloorAssuranceFixtureReader.ReadText("inventory-floor", manifestFilename);
            manifests.Add(AzureInventoryFlattenedKeyManifest.Parse(manifestJson));
        }

        string registryJson =
            InventoryFloorAssuranceFixtureReader.ReadText("inventory-floor", "fnd189-registered-property-reads.json");

        IReadOnlyList<AzureInventoryFlattenedKeyManifestRegisteredRead> reads =
            AzureInventoryFlattenedKeyManifestRegisteredRead.ParseRegistry(registryJson);

        HashSet<string> registeredTypes = reads
            .Select(read => read.ResourceType)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        List<string> uncovered = [];

        foreach (AzureInventoryFlattenedKeyManifest manifest in manifests)
        {
            foreach (AzureInventoryFlattenedKeyManifestEntry entry in manifest.Entries)
            {
                if (!registeredTypes.Contains(entry.ResourceType))
                {
                    uncovered.Add($"{manifest.Family}::{entry.ResourceType}");
                }
            }
        }

        uncovered.Should().BeEmpty($"manifest types missing registry reads: {string.Join("; ", uncovered)}");
    }
}
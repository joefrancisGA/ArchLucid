using ArchLucid.Core.AzureExtractor;

using FluentAssertions;

namespace ArchLucid.Integrations.AzureExtractor.Tests;

[Trait("Category", "Unit")]
public sealed class InventoryFloorFnd189ManifestFixtureTests
{
    public static IEnumerable<object[]> ManifestFiles =>
        InventoryFloorAssuranceFixtureReader
            .ListInventoryFloorManifestFilenames()
            .Select(filename => new object[] { filename });

    [Theory]
    [MemberData(nameof(ManifestFiles))]
    public void Fixture_satisfies_promised_flattened_keys(string manifestFilename)
    {
        string fixtureFilename =
            InventoryFloorAssuranceFixtureReader.ResolveFixtureFilenameForManifest(manifestFilename);

        InventoryFloorFlattenedKeyFixtureVerifier.AssertFixtureSatisfiesManifest(manifestFilename, fixtureFilename);
    }

    [Fact]
    public void Registered_snapshot_reads_are_listed_on_a_manifest_for_their_resource_type()
    {
        IReadOnlyList<string> manifestFilenames = InventoryFloorAssuranceFixtureReader.ListInventoryFloorManifestFilenames();
        List<AzureInventoryFlattenedKeyManifest> manifests = [];

        foreach (string manifestFilename in manifestFilenames)
        {
            string manifestJson = InventoryFloorAssuranceFixtureReader.ReadText("inventory-floor", manifestFilename);
            manifests.Add(AzureInventoryFlattenedKeyManifest.Parse(manifestJson));
        }

        IReadOnlyDictionary<string, HashSet<string>> promisedIndex =
            AzureInventoryFlattenedKeyManifestCatalog.BuildPromisedKeyIndex(manifests);

        string registryJson =
            InventoryFloorAssuranceFixtureReader.ReadText("inventory-floor", "fnd189-registered-property-reads.json");

        IReadOnlyList<AzureInventoryFlattenedKeyManifestRegisteredRead> reads =
            AzureInventoryFlattenedKeyManifestRegisteredRead.ParseRegistry(registryJson);

        IReadOnlyList<string> violations =
            AzureInventoryFlattenedKeyManifestRegisteredRead.FindReadsMissingFromManifest(reads, promisedIndex);

        violations.Should().BeEmpty($"reads missing from manifest: {string.Join("; ", violations)}");
    }
}
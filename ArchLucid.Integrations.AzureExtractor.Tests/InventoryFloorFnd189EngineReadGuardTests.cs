using ArchLucid.Core.AzureExtractor;

using FluentAssertions;

namespace ArchLucid.Integrations.AzureExtractor.Tests;

[Trait("Category", "Unit")]
public sealed class InventoryFloorFnd189EngineReadGuardTests
{
    [Fact]
    public void Registered_reads_have_unique_consumer_resource_type_property_triples()
    {
        IReadOnlyList<AzureInventoryFlattenedKeyManifestRegisteredRead> reads = LoadRegistryReads();

        IReadOnlyList<string> duplicates =
            AzureInventoryFlattenedKeyManifestRegisteredReadEngineGuard.FindDuplicateTriples(reads);

        duplicates.Should().BeEmpty($"duplicate registry triples: {string.Join("; ", duplicates)}");
    }

    [Fact]
    public void Registered_reads_declare_consumers_in_engine_read_guard_oracle()
    {
        IReadOnlyList<AzureInventoryFlattenedKeyManifestRegisteredRead> reads = LoadRegistryReads();
        AzureInventoryFlattenedKeyManifestEngineReadGuardOracle oracle = LoadEngineReadGuardOracle();

        IReadOnlyList<string> missingConsumers =
            AzureInventoryFlattenedKeyManifestRegisteredReadEngineGuard.FindConsumersMissingFromOracle(reads, oracle);

        missingConsumers.Should().BeEmpty($"consumers missing from oracle: {string.Join("; ", missingConsumers)}");
    }

    [Fact]
    public void Registered_reads_property_keys_appear_in_consumer_engine_source()
    {
        IReadOnlyList<AzureInventoryFlattenedKeyManifestRegisteredRead> reads = LoadRegistryReads();
        AzureInventoryFlattenedKeyManifestEngineReadGuardOracle oracle = LoadEngineReadGuardOracle();
        string repoRoot = InventoryFloorRepoRootLocator.Locate();

        IReadOnlyList<string> violations =
            AzureInventoryFlattenedKeyManifestRegisteredReadEngineGuard.FindReadsWhosePropertyKeysAreAbsentFromConsumerSource(
                reads,
                oracle,
                relativePath =>
                {
                    string fullPath = Path.Combine(repoRoot, relativePath);

                    if (!File.Exists(fullPath))
                    {
                        throw new FileNotFoundException($"Engine source file not found for FND-189 guard: '{relativePath}'.", fullPath);
                    }

                    return File.ReadAllText(fullPath);
                });

        violations.Should().BeEmpty($"registry reads absent from consumer source: {string.Join("; ", violations)}");
    }

    [Fact]
    public void Promised_read_guard_rejects_unmanifested_keys_for_fixture_resource_types()
    {
        IReadOnlyDictionary<string, HashSet<string>> promisedIndex = LoadPromisedKeyIndex();

        Action act = () =>
            AzureInventoryFlattenedKeyManifestPromisedReadGuard.EnsureReadAllowedForManifestedResourceType(
                "Microsoft.Storage/storageAccounts",
                "notOnManifest",
                promisedIndex);

        act.Should().Throw<InvalidOperationException>();
    }

    private static IReadOnlyList<AzureInventoryFlattenedKeyManifestRegisteredRead> LoadRegistryReads()
    {
        string registryJson =
            InventoryFloorAssuranceFixtureReader.ReadText("inventory-floor", "fnd189-registered-property-reads.json");

        return AzureInventoryFlattenedKeyManifestRegisteredRead.ParseRegistry(registryJson);
    }

    private static AzureInventoryFlattenedKeyManifestEngineReadGuardOracle LoadEngineReadGuardOracle()
    {
        string oracleJson =
            InventoryFloorAssuranceFixtureReader.ReadText("inventory-floor", "fnd189-engine-read-guard-oracle.json");

        return AzureInventoryFlattenedKeyManifestEngineReadGuardOracle.Parse(oracleJson);
    }

    private static IReadOnlyDictionary<string, HashSet<string>> LoadPromisedKeyIndex()
    {
        IReadOnlyList<string> manifestFilenames = InventoryFloorAssuranceFixtureReader.ListInventoryFloorManifestFilenames();
        List<AzureInventoryFlattenedKeyManifest> manifests = [];

        foreach (string manifestFilename in manifestFilenames)
        {
            string manifestJson = InventoryFloorAssuranceFixtureReader.ReadText("inventory-floor", manifestFilename);
            manifests.Add(AzureInventoryFlattenedKeyManifest.Parse(manifestJson));
        }

        return AzureInventoryFlattenedKeyManifestCatalog.BuildPromisedKeyIndex(manifests);
    }
}
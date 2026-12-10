using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.InfraEvidence.DiagramPeel;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.InfraEvidence;

[Trait("Category", "Unit")]
public sealed class DiagramPeelCatalogSnapshotDeserializationTests
{
    private const string PopulatedJson = """
        {
          "catalogVersion": 2,
          "entries": [
            {
              "armResourceType": "Microsoft.Storage/storageAccounts",
              "peelRank": 10,
              "alwaysDispose": false,
              "isEnabled": true,
              "notes": "peel under budget"
            },
            {
              "armResourceType": "Microsoft.Network/virtualNetworks",
              "alwaysDispose": true,
              "isEnabled": false,
              "notes": "backbone"
            }
          ]
        }
        """;

    [Fact]
    public void Deserialize_null_entries_yields_empty_list_not_null()
    {
        const string json = """
            {
              "entries": null
            }
            """;

        DiagramPeelCatalogSnapshot? snapshot =
            JsonSerializer.Deserialize<DiagramPeelCatalogSnapshot>(json, ContractJson.Default);

        snapshot.Should().NotBeNull();
        snapshot!.Entries.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_omitted_payload_keeps_catalog_version_one_and_empty_entries()
    {
        const string json = "{}";

        DiagramPeelCatalogSnapshot? snapshot =
            JsonSerializer.Deserialize<DiagramPeelCatalogSnapshot>(json, ContractJson.Default);

        snapshot.Should().NotBeNull();
        // CatalogVersion initializes to 1. Omitted entries never call the init setter.
        snapshot!.CatalogVersion.Should().Be(1);
        snapshot.Entries.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_preserves_catalog_version_and_entry_order()
    {
        DiagramPeelCatalogSnapshot? snapshot =
            JsonSerializer.Deserialize<DiagramPeelCatalogSnapshot>(PopulatedJson, ContractJson.Default);

        snapshot.Should().NotBeNull();
        AssertPopulatedSnapshot(snapshot!);
    }

    [Fact]
    public void Deserialize_round_trips_catalog_version_and_entries()
    {
        DiagramPeelCatalogSnapshot? snapshot =
            JsonSerializer.Deserialize<DiagramPeelCatalogSnapshot>(PopulatedJson, ContractJson.Default);

        snapshot.Should().NotBeNull();
        string roundTrip = JsonSerializer.Serialize(snapshot, ContractJson.Default);
        DiagramPeelCatalogSnapshot? restored =
            JsonSerializer.Deserialize<DiagramPeelCatalogSnapshot>(roundTrip, ContractJson.Default);

        restored.Should().NotBeNull();
        AssertPopulatedSnapshot(restored!);
        restored.Entries.Should().Equal(snapshot!.Entries, EntryEquals);
    }

    private static void AssertPopulatedSnapshot(DiagramPeelCatalogSnapshot snapshot)
    {
        snapshot.CatalogVersion.Should().Be(2);
        snapshot.Entries.Should().HaveCount(2);
        AssertEntry(
            snapshot.Entries[0],
            "Microsoft.Storage/storageAccounts",
            10,
            alwaysDispose: false,
            isEnabled: true,
            "peel under budget");
        // Omitted peelRank stays null: a backbone type that must never be peeled.
        AssertEntry(
            snapshot.Entries[1],
            "Microsoft.Network/virtualNetworks",
            null,
            alwaysDispose: true,
            isEnabled: false,
            "backbone");
    }

    private static void AssertEntry(
        DiagramPeelCatalogEntry entry,
        string armResourceType,
        int? peelRank,
        bool alwaysDispose,
        bool isEnabled,
        string notes)
    {
        entry.ArmResourceType.Should().Be(armResourceType);
        entry.PeelRank.Should().Be(peelRank);
        entry.AlwaysDispose.Should().Be(alwaysDispose);
        entry.IsEnabled.Should().Be(isEnabled);
        entry.Notes.Should().Be(notes);
    }

    private static bool EntryEquals(DiagramPeelCatalogEntry left, DiagramPeelCatalogEntry right)
    {
        return left.ArmResourceType == right.ArmResourceType
            && left.PeelRank == right.PeelRank
            && left.AlwaysDispose == right.AlwaysDispose
            && left.IsEnabled == right.IsEnabled
            && left.Notes == right.Notes;
    }
}

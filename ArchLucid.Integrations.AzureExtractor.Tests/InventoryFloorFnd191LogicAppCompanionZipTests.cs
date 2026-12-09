using System.IO.Compression;
using System.Text.Json;

using ArchLucid.Core.AzureExtractor;

using FluentAssertions;

namespace ArchLucid.Integrations.AzureExtractor.Tests;

[Trait("Category", "Unit")]
public sealed class InventoryFloorFnd191LogicAppCompanionZipTests
{
    [Fact]
    public void Hosted_zip_serializes_floor_fixture_logic_app_connection_rows()
    {
        string fixtureJson = InventoryFloorAssuranceFixtureReader.ReadText(
            "inventory-floor",
            "fnd191-logic-app-workflow-reader-get.json");

        using JsonDocument fixture = JsonDocument.Parse(fixtureJson);
        string workflowResourceId = fixture.RootElement.GetProperty("workflowResourceId").GetString()!;
        string workflowName = fixture.RootElement.GetProperty("workflowName").GetString()!;

        IReadOnlyList<AzureInventoryLogicAppConnectionRow> rows =
            AzureInventoryLogicAppConnectionExtractor.ExtractFromWorkflow(
                workflowResourceId,
                workflowName,
                fixture.RootElement.GetProperty("document"));

        rows.Should().NotBeEmpty();

        byte[] zipBytes = HostedAzureExtractorZipBuilder.BuildZip(
            "sub",
            [],
            includeCostRequested: false,
            DateTimeOffset.Parse("2026-12-08T20:30:00Z"),
            logicAppConnections: rows.ToList());

        using MemoryStream stream = new(zipBytes);
        using ZipArchive archive = new(stream, ZipArchiveMode.Read);

        ZipArchiveEntry? entry = archive.GetEntry(AzureExtractorPackageZipEntryNames.LogicAppConnections);

        entry.Should().NotBeNull("logic app connections should always be written when rows are present");

        using Stream entryStream = entry!.Open();
        using JsonDocument document = JsonDocument.Parse(entryStream);

        document.RootElement.GetArrayLength().Should().Be(rows.Count);
    }

    [Fact]
    public void Hosted_zip_writes_logic_app_connections_entry_even_when_collection_is_empty()
    {
        byte[] zipBytes = HostedAzureExtractorZipBuilder.BuildZip(
            "sub",
            [],
            includeCostRequested: false,
            DateTimeOffset.Parse("2026-12-08T20:30:00Z"),
            logicAppConnections: []);

        using MemoryStream stream = new(zipBytes);
        using ZipArchive archive = new(stream, ZipArchiveMode.Read);

        ZipArchiveEntry? entry = archive.GetEntry(AzureExtractorPackageZipEntryNames.LogicAppConnections);

        entry.Should().NotBeNull("explicit empty companion signals collection gap vs missing ZIP entry");

        using Stream entryStream = entry!.Open();
        using JsonDocument document = JsonDocument.Parse(entryStream);

        document.RootElement.ValueKind.Should().Be(JsonValueKind.Array);
        document.RootElement.GetArrayLength().Should().Be(0);
    }
}
using System.IO.Compression;
using System.Text;
using System.Text.Json;

using ArchLucid.Application.AzureExtractor;
using ArchLucid.Core.AzureExtractor;
using ArchLucid.Persistence.BlobStore;

using FluentAssertions;

namespace ArchLucid.Application.Tests.AzureExtractor;

[Trait("Category", "Unit")]
public sealed class AzureExtractorForensicArmDocumentBlobOffloaderTests
{
    [Fact]
    public async Task TryOffloadPackageSpillEntriesAsync_moves_spill_bytes_to_blob_and_rewrites_index()
    {
        const string armId =
            "/subscriptions/11111111-1111-1111-1111-111111111111/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/sa1";
        const string document =
            """{"id":"ARM","type":"Microsoft.Storage/storageAccounts","properties":{"provisioningState":"Succeeded","large":"payload"}}""";
        string spillEntry = AzureInventoryForensicArmResourceDocumentSpillPaths.BuildEntryPath(armId);
        AzureInventoryForensicArmResourceDocumentRow forensicRow = new()
        {
            ResourceId = armId,
            ResourceType = "Microsoft.Storage/storageAccounts",
            CaptureSource = AzureInventoryForensicArmResourceDocumentCaptureSources.List,
            Status = AzureInventoryForensicArmResourceDocumentStatuses.SpilledInPackage,
            DocumentJson = document,
            PackageSpillEntry = spillEntry,
        };

        byte[] zipBytes = BuildZipWithForensicSpill(forensicRow, document);

        InMemoryArtifactBlobStore blobStore = new();
        byte[] offloaded = await AzureExtractorForensicArmDocumentBlobOffloader.TryOffloadPackageSpillEntriesAsync(
            zipBytes,
            blobStore,
            CancellationToken.None);

        using MemoryStream stream = new(offloaded);
        AzureExtractorPackageInventoryReadResult inventory = AzureExtractorPackageInventoryReader.TryReadFromZip(stream);

        inventory.Succeeded.Should().BeTrue();
        AzureInventoryForensicArmResourceDocumentRow row = inventory.ForensicArmResourceDocuments.Should().ContainSingle().Subject;
        row.Status.Should().Be(AzureInventoryForensicArmResourceDocumentStatuses.SpilledToArtifactBlob);
        row.ArtifactBlobUri.Should().NotBeNullOrWhiteSpace();
        row.DocumentJson.Should().BeNull();

        string? hydrated = await blobStore.ReadAsync(row.ArtifactBlobUri!, CancellationToken.None);
        hydrated.Should().Contain("large");

        IReadOnlyList<AzureInventoryForensicArmResourceDocumentRow> hydratedRows =
            await AzureExtractorForensicArmDocumentBlobHydrator.HydrateAsync(
                inventory.ForensicArmResourceDocuments,
                blobStore,
                CancellationToken.None);

        hydratedRows.Should().ContainSingle().Which.DocumentJson.Should().Contain("large");
    }

    private static byte[] BuildZipWithForensicSpill(
        AzureInventoryForensicArmResourceDocumentRow forensicRow,
        string spillDocumentJson)
    {
        JsonSerializerOptions options = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
        object[] indexRows =
        [
            new
            {
                resourceId = forensicRow.ResourceId,
                resourceType = forensicRow.ResourceType,
                captureSource = forensicRow.CaptureSource,
                status = forensicRow.Status,
                apiVersion = forensicRow.ApiVersion,
                document = (string?)null,
                packageSpillEntry = forensicRow.PackageSpillEntry,
                artifactBlobUri = (string?)null,
                warningCode = forensicRow.WarningCode,
            },
        ];

        using MemoryStream output = new();

        using (ZipArchive archive = new(output, ZipArchiveMode.Create, leaveOpen: true))
        {
            WriteEntry(archive, "resources.json", "[]");
            WriteEntry(archive, forensicRow.PackageSpillEntry!, spillDocumentJson);
            WriteEntry(
                archive,
                AzureExtractorPackageZipEntryNames.ForensicArmResourceDocuments,
                JsonSerializer.Serialize(indexRows, options));
        }

        return output.ToArray();
    }

    private static void WriteEntry(ZipArchive archive, string entryName, string content)
    {
        ZipArchiveEntry entry = archive.CreateEntry(entryName, CompressionLevel.Optimal);
        using Stream stream = entry.Open();
        byte[] bytes = Encoding.UTF8.GetBytes(content);
        stream.Write(bytes, 0, bytes.Length);
    }
}
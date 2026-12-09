using System.IO.Compression;
using System.Text;
using System.Text.Json;

using ArchLucid.Core.AzureExtractor;
using ArchLucid.Persistence.BlobStore;

namespace ArchLucid.Application.AzureExtractor;

/// <summary>
///     Moves in-package forensic ARM spill entries to <see cref="IArtifactBlobStore" /> at ingest (inventory FND-187).
/// </summary>
public static class AzureExtractorForensicArmDocumentBlobOffloader
{
    private static readonly JsonSerializerOptions SerializerOptions =
        new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    public static async Task<byte[]> TryOffloadPackageSpillEntriesAsync(
        byte[] zipBytes,
        IArtifactBlobStore blobStore,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(zipBytes);
        ArgumentNullException.ThrowIfNull(blobStore);

        if (!blobStore.CanWrite)
        {
            return zipBytes;
        }

        using MemoryStream readStream = new(zipBytes, writable: false);
        AzureExtractorPackageInventoryReadResult inventory =
            AzureExtractorPackageInventoryReader.TryReadFromZip(readStream);

        if (!inventory.Succeeded || !inventory.ForensicArmResourceDocumentsFilePresent)
        {
            return zipBytes;
        }

        List<AzureInventoryForensicArmResourceDocumentRow> rewritten = [];
        HashSet<string> removedZipEntries = new(StringComparer.OrdinalIgnoreCase);
        bool anyOffloaded = false;

        foreach (AzureInventoryForensicArmResourceDocumentRow row in inventory.ForensicArmResourceDocuments)
        {
            if (row.Status != AzureInventoryForensicArmResourceDocumentStatuses.SpilledInPackage
                || string.IsNullOrWhiteSpace(row.DocumentJson))
            {
                rewritten.Add(row);

                continue;
            }

            if (!string.IsNullOrWhiteSpace(row.PackageSpillEntry))
            {
                removedZipEntries.Add(row.PackageSpillEntry.Trim());
            }

            string logicalBlobName =
                AzureExtractorForensicArmDocumentBlobKeys.BuildLogicalBlobName(row.ResourceId, row.DocumentJson);
            string? blobUri = await blobStore.TryGetExistingUriAsync(
                AzureExtractorForensicArmDocumentBlobKeys.ContainerName,
                logicalBlobName,
                cancellationToken).ConfigureAwait(false);

            if (blobUri is null)
            {
                blobUri = await blobStore.WriteAsync(
                    AzureExtractorForensicArmDocumentBlobKeys.ContainerName,
                    logicalBlobName,
                    row.DocumentJson,
                    cancellationToken).ConfigureAwait(false);
            }

            rewritten.Add(new AzureInventoryForensicArmResourceDocumentRow
            {
                ResourceId = row.ResourceId,
                ResourceType = row.ResourceType,
                CaptureSource = row.CaptureSource,
                Status = AzureInventoryForensicArmResourceDocumentStatuses.SpilledToArtifactBlob,
                ApiVersion = row.ApiVersion,
                DocumentJson = null,
                PackageSpillEntry = null,
                ArtifactBlobUri = blobUri,
                WarningCode = row.WarningCode,
            });
            anyOffloaded = true;
        }

        if (!anyOffloaded)
        {
            return zipBytes;
        }

        return RebuildZip(zipBytes, rewritten, removedZipEntries);
    }

    private static byte[] RebuildZip(
        byte[] zipBytes,
        IReadOnlyList<AzureInventoryForensicArmResourceDocumentRow> forensicRows,
        IReadOnlySet<string> removedZipEntries)
    {
        using MemoryStream input = new(zipBytes, writable: false);
        using MemoryStream output = new();

        object[] indexRows = forensicRows
            .Select(static row => new
            {
                resourceId = row.ResourceId,
                resourceType = row.ResourceType,
                captureSource = row.CaptureSource,
                status = row.Status,
                apiVersion = row.ApiVersion,
                document = row.Status == AzureInventoryForensicArmResourceDocumentStatuses.SpilledInPackage
                    || row.Status == AzureInventoryForensicArmResourceDocumentStatuses.SpilledToArtifactBlob
                    ? null
                    : row.DocumentJson,
                packageSpillEntry = row.PackageSpillEntry,
                artifactBlobUri = row.ArtifactBlobUri,
                warningCode = row.WarningCode,
            })
            .ToArray<object>();

        string forensicIndexJson = JsonSerializer.Serialize(indexRows, SerializerOptions);

        using (ZipArchive readArchive = new(input, ZipArchiveMode.Read, leaveOpen: true))
        using (ZipArchive writeArchive = new(output, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (ZipArchiveEntry entry in readArchive.Entries)
            {
                string entryPath = string.IsNullOrEmpty(entry.FullName) ? entry.Name : entry.FullName;

                if (removedZipEntries.Contains(entryPath)
                    || removedZipEntries.Contains(entry.Name))
                {
                    continue;
                }

                if (string.Equals(entryPath, AzureExtractorPackageZipEntryNames.ForensicArmResourceDocuments, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(entry.Name, AzureExtractorPackageZipEntryNames.ForensicArmResourceDocuments, StringComparison.OrdinalIgnoreCase))
                {
                    WriteUtf8Entry(writeArchive, AzureExtractorPackageZipEntryNames.ForensicArmResourceDocuments, forensicIndexJson);

                    continue;
                }

                ZipArchiveEntry copied = writeArchive.CreateEntry(entryPath, CompressionLevel.Optimal);
                using Stream source = entry.Open();
                using Stream destination = copied.Open();
                source.CopyTo(destination);
            }
        }

        return output.ToArray();
    }

    private static void WriteUtf8Entry(ZipArchive archive, string entryName, string content)
    {
        ZipArchiveEntry entry = archive.CreateEntry(entryName, CompressionLevel.Optimal);
        using Stream stream = entry.Open();
        byte[] bytes = Encoding.UTF8.GetBytes(content);
        stream.Write(bytes, 0, bytes.Length);
    }
}
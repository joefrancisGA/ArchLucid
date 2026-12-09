using ArchLucid.Core.AzureExtractor;
using ArchLucid.Persistence.BlobStore;

namespace ArchLucid.Application.AzureExtractor;

/// <summary>Loads forensic ARM JSON from <see cref="IArtifactBlobStore" /> when the package index holds a pointer only.</summary>
public static class AzureExtractorForensicArmDocumentBlobHydrator
{
    public static async Task<IReadOnlyList<AzureInventoryForensicArmResourceDocumentRow>> HydrateAsync(
        IReadOnlyList<AzureInventoryForensicArmResourceDocumentRow> rows,
        IArtifactBlobStore blobStore,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(blobStore);

        if (rows.Count == 0)
        {
            return rows;
        }

        List<AzureInventoryForensicArmResourceDocumentRow> hydrated = [];

        foreach (AzureInventoryForensicArmResourceDocumentRow row in rows)
        {
            if (row.Status != AzureInventoryForensicArmResourceDocumentStatuses.SpilledToArtifactBlob
                || string.IsNullOrWhiteSpace(row.ArtifactBlobUri)
                || !string.IsNullOrWhiteSpace(row.DocumentJson))
            {
                hydrated.Add(row);

                continue;
            }

            string? documentJson = await blobStore.ReadAsync(row.ArtifactBlobUri, cancellationToken).ConfigureAwait(false);

            hydrated.Add(new AzureInventoryForensicArmResourceDocumentRow
            {
                ResourceId = row.ResourceId,
                ResourceType = row.ResourceType,
                CaptureSource = row.CaptureSource,
                Status = row.Status,
                ApiVersion = row.ApiVersion,
                DocumentJson = documentJson,
                PackageSpillEntry = row.PackageSpillEntry,
                ArtifactBlobUri = row.ArtifactBlobUri,
                WarningCode = row.WarningCode,
            });
        }

        return hydrated;
    }
}
namespace ArchLucid.Core.Persistence.ApplicationPorts.BlobStore;

/// <summary>Vendor-neutral tenant-scoped artifact blob operations; Azure SDK types stay inside persistence adapters.</summary>
public interface ITenantRegionalArtifactBlobClient
{
    Task EnsureContainerExistsAsync(string containerName, CancellationToken ct);

    Task UploadAsync(
        string containerName,
        string blobName,
        BinaryData content,
        string? contentType,
        CancellationToken ct);

    Task<bool> BlobExistsAsync(string containerName, string blobName, CancellationToken ct);

    Task<byte[]?> TryDownloadAsync(string containerName, string blobName, CancellationToken ct);

    Task<string?> TryGetBlobAbsoluteUriAsync(string containerName, string blobName, CancellationToken ct);

    Task<string?> TryReadTextByAbsoluteUriAsync(string blobAbsoluteUri, CancellationToken ct);
}
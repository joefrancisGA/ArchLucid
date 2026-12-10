using ArchLucid.Core.Persistence.ApplicationPorts.BlobStore;

using Azure;
using Azure.Core;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;

namespace ArchLucid.Persistence.BlobStore;

/// <summary>Azure Blob Storage adapter for <see cref="ITenantRegionalArtifactBlobClient" />.</summary>
public sealed class AzureTenantRegionalArtifactBlobClient(BlobServiceClient serviceClient, TokenCredential credential)
    : ITenantRegionalArtifactBlobClient
{
    internal BlobServiceClient ServiceClient => _serviceClient;

    private readonly BlobServiceClient _serviceClient =
        serviceClient ?? throw new ArgumentNullException(nameof(serviceClient));

    private readonly TokenCredential _credential = credential ?? throw new ArgumentNullException(nameof(credential));

    public async Task EnsureContainerExistsAsync(string containerName, CancellationToken ct)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(containerName);

        BlobContainerClient container = _serviceClient.GetBlobContainerClient(containerName.ToLowerInvariant());

        await container.CreateIfNotExistsAsync(cancellationToken: ct).ConfigureAwait(false);
    }

    public async Task UploadAsync(
        string containerName,
        string blobName,
        BinaryData content,
        string? contentType,
        CancellationToken ct)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(containerName);
        ArgumentException.ThrowIfNullOrWhiteSpace(blobName);
        ArgumentNullException.ThrowIfNull(content);

        BlobContainerClient container = _serviceClient.GetBlobContainerClient(containerName.ToLowerInvariant());

        await container.CreateIfNotExistsAsync(cancellationToken: ct).ConfigureAwait(false);

        BlobClient blob = container.GetBlobClient(blobName);

        await blob.UploadAsync(
                content,
                new BlobUploadOptions
                {
                    HttpHeaders = new BlobHttpHeaders { ContentType = contentType ?? "application/octet-stream" }
                },
                ct)
            .ConfigureAwait(false);
    }

    public async Task<bool> BlobExistsAsync(string containerName, string blobName, CancellationToken ct)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(containerName);
        ArgumentException.ThrowIfNullOrWhiteSpace(blobName);

        BlobContainerClient container = _serviceClient.GetBlobContainerClient(containerName.ToLowerInvariant());
        BlobClient blob = container.GetBlobClient(blobName);

        return await blob.ExistsAsync(ct).ConfigureAwait(false);
    }

    public async Task<byte[]?> TryDownloadAsync(string containerName, string blobName, CancellationToken ct)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(containerName);
        ArgumentException.ThrowIfNullOrWhiteSpace(blobName);

        BlobContainerClient container = _serviceClient.GetBlobContainerClient(containerName.ToLowerInvariant());
        BlobClient blob = container.GetBlobClient(blobName);

        try
        {
            Response<BlobDownloadResult> response = await blob.DownloadContentAsync(ct).ConfigureAwait(false);
            return response.Value.Content.ToArray();
        }
        catch (RequestFailedException ex) when (ex.Status == 404
                                                && ex.ErrorCode is ("BlobNotFound" or "ContainerNotFound"))
        {
            return null;
        }
    }

    public async Task<string?> TryGetBlobAbsoluteUriAsync(string containerName, string blobName, CancellationToken ct)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(containerName);
        ArgumentException.ThrowIfNullOrWhiteSpace(blobName);

        BlobContainerClient container = _serviceClient.GetBlobContainerClient(containerName.ToLowerInvariant());
        BlobClient blob = container.GetBlobClient(blobName);

        if (!await blob.ExistsAsync(ct).ConfigureAwait(false))
            return null;

        return blob.Uri.ToString();
    }

    public async Task<string?> TryReadTextByAbsoluteUriAsync(string blobAbsoluteUri, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        if (string.IsNullOrWhiteSpace(blobAbsoluteUri))
            return null;

        BlobClient blob = new(new Uri(blobAbsoluteUri, UriKind.Absolute), _credential);

        try
        {
            Response<BlobDownloadResult> response = await blob.DownloadContentAsync(ct).ConfigureAwait(false);

            return response.Value.Content.ToString();
        }
        catch (RequestFailedException ex) when (ex.Status == 404
                                                && ex.ErrorCode is ("BlobNotFound" or "ContainerNotFound"))
        {
            return null;
        }
    }
}
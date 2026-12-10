using ArchLucid.Core.Persistence.ApplicationPorts.BlobStore;
using ArchLucid.Core.Scoping;

using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;

namespace ArchLucid.Persistence.BlobStore;

/// <summary>Azure binary artifact I/O, using the active tenant for both regional routing and path prefixing.</summary>
public sealed class AzureTenantArtifactBytesStore(
    ITenantRegionalArtifactBlobClients regionalClients,
    IScopeContextProvider scopeProvider) : ITenantArtifactBytesStore
{
    private readonly ITenantRegionalArtifactBlobClients _regionalClients =
        regionalClients ?? throw new ArgumentNullException(nameof(regionalClients));

    private readonly IScopeContextProvider _scopeProvider =
        scopeProvider ?? throw new ArgumentNullException(nameof(scopeProvider));

    public async Task<string> WriteAsync(
        string containerName,
        string logicalName,
        byte[] content,
        string contentType,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentException.ThrowIfNullOrWhiteSpace(contentType);
        string scopedName = ArtifactBlobTenantPaths.PrefixWithTenant(_scopeProvider, logicalName);
        BlobContainerClient container = await GetContainerAsync(containerName, cancellationToken).ConfigureAwait(false);
        await container.CreateIfNotExistsAsync(cancellationToken: cancellationToken).ConfigureAwait(false);
        BlobClient blob = container.GetBlobClient(scopedName);
        await blob.UploadAsync(
                new BinaryData(content),
                new BlobUploadOptions { HttpHeaders = new BlobHttpHeaders { ContentType = contentType } },
                cancellationToken)
            .ConfigureAwait(false);
        return blob.Uri.ToString();
    }

    public async Task<byte[]?> TryReadAsync(
        string containerName,
        string logicalName,
        CancellationToken cancellationToken)
    {
        string scopedName = ArtifactBlobTenantPaths.PrefixWithTenant(_scopeProvider, logicalName);
        BlobContainerClient container = await GetContainerAsync(containerName, cancellationToken).ConfigureAwait(false);
        BlobClient blob = container.GetBlobClient(scopedName);

        if (!await blob.ExistsAsync(cancellationToken).ConfigureAwait(false))
            return null;

        return (await blob.DownloadContentAsync(cancellationToken).ConfigureAwait(false)).Value.Content.ToArray();
    }

    private async Task<BlobContainerClient> GetContainerAsync(string name, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        BlobServiceClient client = await _regionalClients
            .GetArtifactsBlobServiceClientAsync(_scopeProvider.GetCurrentScope().TenantId, cancellationToken)
            .ConfigureAwait(false);
        return client.GetBlobContainerClient(name.ToLowerInvariant());
    }
}

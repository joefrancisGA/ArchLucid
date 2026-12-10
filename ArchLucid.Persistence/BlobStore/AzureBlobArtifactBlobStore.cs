using ArchLucid.Core.Persistence.ApplicationPorts.BlobStore;
using ArchLucid.Core.Scoping;

using Azure.Core;
using Azure.Storage.Blobs;

namespace ArchLucid.Persistence.BlobStore;

/// <summary>Azure-backed <see cref="IArtifactBlobStore" /> using vendor-neutral tenant blob access.</summary>
public sealed class AzureBlobArtifactBlobStore(
    ITenantRegionalArtifactBlobClients regionalClients,
    TokenCredential credential,
    IScopeContextProvider scopeProvider) : IArtifactBlobStore
{
    private readonly TokenCredential _credential = credential ?? throw new ArgumentNullException(nameof(credential));

    private readonly ITenantRegionalArtifactBlobClients _regionalClients =
        regionalClients ?? throw new ArgumentNullException(nameof(regionalClients));

    private readonly IScopeContextProvider _scopeProvider =
        scopeProvider ?? throw new ArgumentNullException(nameof(scopeProvider));

    public async Task<string> WriteAsync(string containerName, string blobName, string content, CancellationToken ct)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(containerName);
        ArgumentException.ThrowIfNullOrWhiteSpace(blobName);

        ITenantRegionalArtifactBlobClient blobClient = await ScopedClientAsync(ct).ConfigureAwait(false);

        string scopedBlobName = ArtifactBlobTenantPaths.PrefixWithTenant(_scopeProvider, blobName);

        await blobClient.UploadAsync(
                containerName,
                scopedBlobName,
                new BinaryData(content),
                "application/json; charset=utf-8",
                ct)
            .ConfigureAwait(false);

        return await blobClient.TryGetBlobAbsoluteUriAsync(containerName, scopedBlobName, ct).ConfigureAwait(false)
               ?? throw new InvalidOperationException("Blob URI was not available immediately after upload.");
    }

    public async Task<string?> TryGetExistingUriAsync(string containerName, string logicalBlobName, CancellationToken ct)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(containerName);
        ArgumentException.ThrowIfNullOrWhiteSpace(logicalBlobName);

        ITenantRegionalArtifactBlobClient blobClient = await ScopedClientAsync(ct).ConfigureAwait(false);

        string scopedBlobName = ArtifactBlobTenantPaths.PrefixWithTenant(_scopeProvider, logicalBlobName);

        return await blobClient.TryGetBlobAbsoluteUriAsync(containerName, scopedBlobName, ct).ConfigureAwait(false);
    }

    public async Task<string?> ReadAsync(string blobUri, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        if (string.IsNullOrWhiteSpace(blobUri))
            return null;

        BlobClient blob = new(new Uri(blobUri, UriKind.Absolute), _credential);

        ArtifactBlobTenantPaths.EnsureReadBlobNameMatchesTenant(_scopeProvider, blob.Name);

        ITenantRegionalArtifactBlobClient blobClient = await ScopedClientAsync(ct).ConfigureAwait(false);

        return await blobClient.TryReadTextByAbsoluteUriAsync(blobUri, ct).ConfigureAwait(false);
    }

    private Task<ITenantRegionalArtifactBlobClient> ScopedClientAsync(CancellationToken ct)

        => _regionalClients.GetArtifactsBlobClientAsync(_scopeProvider.GetCurrentScope().TenantId, ct);
}

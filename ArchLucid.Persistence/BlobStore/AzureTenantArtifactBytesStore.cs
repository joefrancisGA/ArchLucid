using ArchLucid.Core.Persistence.ApplicationPorts.BlobStore;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Persistence.BlobStore;

/// <summary>Azure binary artifact I/O via <see cref="ITenantRegionalArtifactBlobClient" />; Azure SDK types stay inside regional adapters.</summary>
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

        string normalizedContainer = NormalizeContainerName(containerName);
        Guid tenantId = _scopeProvider.GetCurrentScope().TenantId;
        string scopedName = ArtifactBlobTenantPaths.PrefixWithTenant(_scopeProvider, logicalName);
        ITenantRegionalArtifactBlobClient blobClient = await _regionalClients
            .GetArtifactsBlobClientAsync(tenantId, cancellationToken)
            .ConfigureAwait(false);

        await blobClient.EnsureContainerExistsAsync(normalizedContainer, cancellationToken).ConfigureAwait(false);
        await blobClient
            .UploadAsync(normalizedContainer, scopedName, new BinaryData(content), contentType, cancellationToken)
            .ConfigureAwait(false);

        string? uri = await blobClient
            .TryGetBlobAbsoluteUriAsync(normalizedContainer, scopedName, cancellationToken)
            .ConfigureAwait(false);

        // Some ITenantRegionalArtifactBlobClient implementations may intentionally be unable to compute
        // an absolute URI (e.g., private endpoints, SAS-only access, or non-HTTP addressing). Since the
        // upload already succeeded, return a deterministic identifier rather than throwing.
        if (!string.IsNullOrWhiteSpace(uri))
            return uri;

        // Fallback: relative identifier that callers can persist/log and later resolve via this store.
        return $"{normalizedContainer}/{scopedName}";
    }

    public async Task<byte[]?> TryReadAsync(
        string containerName,
        string logicalName,
        CancellationToken cancellationToken)
    {
        string normalizedContainer = NormalizeContainerName(containerName);
        Guid tenantId = _scopeProvider.GetCurrentScope().TenantId;
        string scopedName = ArtifactBlobTenantPaths.PrefixWithTenant(_scopeProvider, logicalName);
        ITenantRegionalArtifactBlobClient blobClient = await _regionalClients
            .GetArtifactsBlobClientAsync(tenantId, cancellationToken)
            .ConfigureAwait(false);

        return await blobClient.TryDownloadAsync(normalizedContainer, scopedName, cancellationToken).ConfigureAwait(false);
    }

    private static string NormalizeContainerName(string containerName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(containerName);

        return containerName.ToLowerInvariant();
    }
}
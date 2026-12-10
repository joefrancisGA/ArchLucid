using ArchLucid.Core.Persistence.ApplicationPorts.BlobStore;

using Azure.Storage.Blobs;

namespace ArchLucid.Persistence.BlobStore;

/// <summary>Persistence-only escape hatch for infrastructure that still needs block-blob SDK types.</summary>
internal static class ITenantRegionalArtifactBlobClientsExtensions
{
    internal static async Task<BlobServiceClient> GetAzureBlobServiceClientAsync(
        this ITenantRegionalArtifactBlobClients regionalClients,
        Guid tenantId,
        CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(regionalClients);

        ITenantRegionalArtifactBlobClient client = await regionalClients.GetArtifactsBlobClientAsync(tenantId, ct)
            .ConfigureAwait(false);

        if (client is AzureTenantRegionalArtifactBlobClient azureClient)
            return azureClient.ServiceClient;

        throw new InvalidOperationException(
            "Azure Blob SDK client is only available when the registered artifact blob adapter is Azure-backed.");
    }
}
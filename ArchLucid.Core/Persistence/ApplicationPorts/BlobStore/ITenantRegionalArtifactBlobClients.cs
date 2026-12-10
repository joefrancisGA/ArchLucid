using ArchLucid.Core.Tenancy;

namespace ArchLucid.Core.Persistence.ApplicationPorts.BlobStore;

/// <summary>Resolves tenant-scoped artifact blob access using <see cref="ITenantRepository" /> and regional routing.</summary>
public interface ITenantRegionalArtifactBlobClients
{
    Task<ITenantRegionalArtifactBlobClient> GetArtifactsBlobClientAsync(Guid tenantId, CancellationToken ct);
}

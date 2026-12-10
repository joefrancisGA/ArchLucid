using ArchLucid.Core.Persistence.ApplicationPorts.BlobStore;
using ArchLucid.Core.Tenancy;

using Azure.Core;

namespace ArchLucid.Persistence.BlobStore;

public sealed class TenantRegionalArtifactBlobClients(
    RegionalArtifactBlobClientFactory clientFactory,
    ITenantRepository tenantRepository,
    TokenCredential credential) : ITenantRegionalArtifactBlobClients
{
    private readonly RegionalArtifactBlobClientFactory _clientFactory =
        clientFactory ?? throw new ArgumentNullException(nameof(clientFactory));

    private readonly ITenantRepository _tenantRepository =
        tenantRepository ?? throw new ArgumentNullException(nameof(tenantRepository));

    private readonly TokenCredential _credential = credential ?? throw new ArgumentNullException(nameof(credential));

    public async Task<ITenantRegionalArtifactBlobClient> GetArtifactsBlobClientAsync(Guid tenantId, CancellationToken ct)
    {
        TenantRecord? tenant = await _tenantRepository.GetByIdAsync(tenantId, ct);

        string region =
            tenant is null ? TenantDataRegions.Default : TenantDataRegions.NormalizeOptional(tenant.DataRegion);

        return new AzureTenantRegionalArtifactBlobClient(_clientFactory.Resolve(region), _credential);
    }
}

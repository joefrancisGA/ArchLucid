namespace ArchLucid.Contracts.Abstractions.Integrations;

/// <summary>
///     Collects a schema v1 Azure extractor ZIP via WIF-authenticated ARM requests. Some collection steps use POST,
///     including optional App Service configuration lookups for hostname hints.
/// </summary>
public interface IHostedAzureExtractorClient
{
    Task<HostedAzureExtractorCollectionResult> CollectZipAsync(
        HostedAzureExtractorCollectionRequest request,
        CancellationToken cancellationToken);
}

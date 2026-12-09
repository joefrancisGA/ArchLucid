using ArchLucid.Contracts.Architecture;

namespace ArchLucid.Application.Architecture;

public interface IDeploymentConfigurationProvenanceQueryService
{
    Task<DeploymentConfigurationProvenanceResponse?> TryGetByRunIdAsync(
        string runId,
        CancellationToken cancellationToken = default);
}
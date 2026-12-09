using ArchLucid.Contracts.Architecture;

namespace ArchLucid.Application.Architecture;

public sealed class SystemicRootCauseDurableRemediationQueryService(
    IDeploymentConfigurationProvenanceQueryService deploymentProvenanceQueryService,
    ISystemicRootCauseCandidateQueryService systemicRootCauseCandidateQueryService)
    : ISystemicRootCauseDurableRemediationQueryService
{
    private readonly IDeploymentConfigurationProvenanceQueryService _deploymentProvenanceQueryService =
        deploymentProvenanceQueryService
        ?? throw new ArgumentNullException(nameof(deploymentProvenanceQueryService));

    private readonly ISystemicRootCauseCandidateQueryService _systemicRootCauseCandidateQueryService =
        systemicRootCauseCandidateQueryService
        ?? throw new ArgumentNullException(nameof(systemicRootCauseCandidateQueryService));

    public async Task<SystemicRootCauseDurableRemediationResponse?> TryGetByRunIdAsync(
        string runId,
        CancellationToken cancellationToken = default)
    {
        SystemicRootCauseCandidateResponse? candidates =
            await _systemicRootCauseCandidateQueryService.TryGetByRunIdAsync(runId, cancellationToken).ConfigureAwait(false);

        if (candidates is null || candidates.Candidates.Count == 0)
        {
            return null;
        }

        DeploymentConfigurationProvenanceResponse? provenance =
            await _deploymentProvenanceQueryService.TryGetByRunIdAsync(runId, cancellationToken).ConfigureAwait(false);

        if (provenance is null || provenance.Graphs.Count == 0)
        {
            return null;
        }

        return DeploymentProvenanceDurableRemediationEvaluator.Evaluate(provenance, candidates.Candidates);
    }
}
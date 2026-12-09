using ArchLucid.Contracts.Architecture;

namespace ArchLucid.Application.Architecture;

public sealed class SystemicRootCauseCandidateQueryService(
    IDeploymentConfigurationProvenanceQueryService deploymentProvenanceQueryService)
    : ISystemicRootCauseCandidateQueryService
{
    private readonly IDeploymentConfigurationProvenanceQueryService _deploymentProvenanceQueryService =
        deploymentProvenanceQueryService
        ?? throw new ArgumentNullException(nameof(deploymentProvenanceQueryService));

    public async Task<SystemicRootCauseCandidateResponse?> TryGetByRunIdAsync(
        string runId,
        CancellationToken cancellationToken = default)
    {
        DeploymentConfigurationProvenanceResponse? provenance =
            await _deploymentProvenanceQueryService.TryGetByRunIdAsync(runId, cancellationToken).ConfigureAwait(false);

        if (provenance is null || provenance.Graphs.Count == 0)
        {
            return null;
        }

        IReadOnlyList<SystemicRootCauseCandidate> candidates =
            DeploymentProvenanceSystemicRootCauseAnalyzer.IdentifyCandidates(provenance.Graphs);

        if (candidates.Count == 0)
        {
            return null;
        }

        return new SystemicRootCauseCandidateResponse
        {
            ContextSnapshotId = provenance.ContextSnapshotId,
            AdvisoryTerraformInventorySnapshotId = provenance.AdvisoryTerraformInventorySnapshotId,
            Candidates = candidates.ToList(),
        };
    }
}
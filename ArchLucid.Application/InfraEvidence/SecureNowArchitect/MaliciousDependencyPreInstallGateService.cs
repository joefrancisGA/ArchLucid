using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

internal sealed class MaliciousDependencyPreInstallGateService(
    IVerifiedMaliciousDependencyCatalogSource catalogSource,
    TimeProvider clock) : IMaliciousDependencyPreInstallGateService
{
    public async Task<MaliciousDependencyPreInstallGateResult> EvaluateAsync(
        ScopeContext scope,
        MaliciousDependencyAuthorizedEvidenceRequest request,
        string mode,
        IReadOnlyList<MaliciousDependencyInstallPolicyException>? exceptions,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        cancellationToken.ThrowIfCancellationRequested();

        if (scope.TenantId == Guid.Empty || request.Artifacts.Count == 0)
            return new(mode, true, []);

        RuntimeObservationRequest observationScope = new(
            request.Scope.TenantId,
            request.Scope.WorkspaceId,
            request.Scope.ProjectId,
            request.Scope.ResourceId.Trim(),
            request.Scope.DeploymentGeneration.Trim(),
            request.Scope.RuntimeFamily.Trim());

        VerifiedDependencyCatalog? catalog = await catalogSource.ReadAsync(observationScope, cancellationToken);
        if (catalog is null)
            return new(mode, true, []);

        var mapped = new List<DependencyEvidenceArtifact>();
        foreach (MaliciousDependencyEvidenceArtifactInput artifact in request.Artifacts)
        {
            if (!MaliciousDependencyEvidenceArtifactMapper.TryMap(artifact, out DependencyEvidenceArtifact mappedArtifact))
                return new(mode, true, []);

            mapped.Add(mappedArtifact);
        }

        AuthorizedDependencyAssessmentResult assessment =
            DependencyEvidenceAssessment.AssessAuthorizedArtifacts(mapped, catalog, clock.GetUtcNow());

        return MaliciousDependencyPreInstallEvaluator.Evaluate(assessment, mode, clock.GetUtcNow(), exceptions);
    }
}

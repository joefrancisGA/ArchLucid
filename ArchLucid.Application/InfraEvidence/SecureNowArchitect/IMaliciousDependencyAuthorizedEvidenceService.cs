using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

public sealed record MaliciousDependencyEvidenceArtifactInput(
    string Kind,
    string Json,
    string EvidenceId,
    DateTimeOffset ObservedAt);

public sealed record MaliciousDependencyObservationScope(
    Guid TenantId,
    Guid WorkspaceId,
    Guid ProjectId,
    string ResourceId,
    string DeploymentGeneration,
    string RuntimeFamily);

public sealed record MaliciousDependencyAuthorizedEvidenceRequest(
    MaliciousDependencyObservationScope Scope,
    IReadOnlyList<MaliciousDependencyEvidenceArtifactInput> Artifacts,
    TimeSpan IdentityBindingMaximumAge,
    string? PreInstallPolicyMode = null,
    IReadOnlyList<MaliciousDependencyInstallPolicyException>? PreInstallExceptions = null);

public sealed record MaliciousDependencyAuthorizedEvidenceResult(
    bool CatalogAvailable,
    bool InventoriesParsedCompletely,
    int ActionableFindingCount,
    int IngestedFindingCount,
    int IngestedBlastRadiusFindingCount,
    int IdentityExposureCount,
    IReadOnlyList<MaliciousDependencyIdentityExposureSummary> IdentityExposures,
    MaliciousDependencyPreInstallGateResult? PreInstallGate = null);

public interface IMaliciousDependencyAuthorizedEvidenceService
{
    Task<MaliciousDependencyAuthorizedEvidenceResult> AssessIngestAsync(
        ScopeContext scope,
        MaliciousDependencyAuthorizedEvidenceRequest request,
        string actorId,
        CancellationToken cancellationToken = default);
}

public interface IMaliciousDependencyPreInstallGateService
{
    Task<MaliciousDependencyPreInstallGateResult> EvaluateAsync(
        ScopeContext scope,
        MaliciousDependencyAuthorizedEvidenceRequest request,
        string mode,
        IReadOnlyList<MaliciousDependencyInstallPolicyException>? exceptions,
        CancellationToken cancellationToken = default);
}

using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

/// <summary>Separates declaration, deployed evidence and observation for one Azure Storage control property.</summary>
internal static class TerraformDeploymentPropertyTrace
{
    internal const string Property = "allowBlobPublicAccess";
    internal sealed record Declaration(ProjectScopeKey Scope, Guid ResourceId, string ModuleAddress,
        string SourceRevision, Guid EvidenceId, bool? Intended);
    internal sealed record Deployment(ProjectScopeKey Scope, Guid ResourceId, string ModuleAddress,
        string SourceRevision, Guid DeploymentId, Guid EvidenceId, DateTimeOffset DeployedUtc, bool? Deployed);
    internal sealed record Observation(ProjectSnapshotScopeKey Scope, Guid ResourceId, Guid DeploymentId,
        Guid EvidenceId, DateTimeOffset ObservedUtc, bool? Observed);
    internal sealed record Trace(Declaration? Declaration, Deployment? Deployment, Observation? Observation,
        bool MatchesDeploymentLineage, bool? DivergesFromIntent);

    internal static Trace Build(ProjectSnapshotScopeKey scope, Guid resourceId, Declaration? source,
        Deployment? deployed, Observation? observed, DateTimeOffset asOfUtc)
    {
        var intended = source is { } declaration && declaration.Scope == scope.Project
            && declaration.ResourceId == resourceId && resourceId != Guid.Empty && declaration.EvidenceId != Guid.Empty
            && Token(declaration.ModuleAddress) && Token(declaration.SourceRevision) ? declaration : null;
        var applied = deployed is { } deployment && intended is not null && deployment.Scope == scope.Project
            && deployment.ResourceId == resourceId && deployment.ModuleAddress == intended.ModuleAddress
            && deployment.SourceRevision == intended.SourceRevision && deployment.DeploymentId != Guid.Empty
            && deployment.EvidenceId != Guid.Empty && deployment.DeployedUtc.Offset == TimeSpan.Zero
            && asOfUtc.Offset == TimeSpan.Zero && deployment.DeployedUtc <= asOfUtc ? deployment : null;
        var runtime = observed is { } observation && observation.Scope == scope && resourceId != Guid.Empty
            && observation.ResourceId == resourceId && observation.EvidenceId != Guid.Empty
            && observation.ObservedUtc.Offset == TimeSpan.Zero && asOfUtc.Offset == TimeSpan.Zero
            && observation.ObservedUtc <= asOfUtc ? observation : null;
        bool bound = applied is not null && runtime is not null && runtime.DeploymentId == applied.DeploymentId
            && runtime.ObservedUtc >= applied.DeployedUtc;

        return new(intended, applied, runtime, bound,
            bound && intended!.Intended is bool wanted && runtime!.Observed is bool seen ? wanted != seen : null);
    }

    private static bool Token(string? value) => value is { Length: > 0 and <= 256 }
        && !string.IsNullOrWhiteSpace(value) && value == value.Trim() && !value.Any(char.IsControl);
}

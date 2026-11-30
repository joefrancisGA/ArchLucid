using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

internal static class MaliciousDependencyEvidenceArtifactMapper
{
    internal static bool TryMap(
        MaliciousDependencyEvidenceArtifactInput input, out DependencyEvidenceArtifact artifact)
    {
        artifact = null!;
        if (input is null || string.IsNullOrWhiteSpace(input.EvidenceId) || string.IsNullOrWhiteSpace(input.Kind))
            return false;
        if (input.Json is not { Length: > 0 and <= 2_097_152 })
            return false;
        DependencyEvidenceArtifactKind? kind = input.Kind.Trim().ToLowerInvariant() switch
        {
            "cyclonedx-sbom" or "sbom" => DependencyEvidenceArtifactKind.CycloneDxSbom,
            "npm-lock" or "package-lock" => DependencyEvidenceArtifactKind.NpmPackageLock,
            "container-workload" or "kubernetes-manifest" => DependencyEvidenceArtifactKind.ContainerWorkloadManifest,
            "nuget-lock" or "packages-lock" => DependencyEvidenceArtifactKind.NuGetPackagesLock,
            "oci-image-index" or "oci-index" => DependencyEvidenceArtifactKind.OciImageIndex,
            _ => null,
        };
        if (kind is null)
            return false;
        artifact = new(kind.Value, input.Json, input.EvidenceId.Trim(), input.ObservedAt);
        return true;
    }
}

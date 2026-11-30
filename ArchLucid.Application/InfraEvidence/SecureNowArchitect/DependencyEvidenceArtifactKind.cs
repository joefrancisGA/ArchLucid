namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

internal enum DependencyEvidenceArtifactKind
{
    CycloneDxSbom = 0,
    NpmPackageLock = 1,
    ContainerWorkloadManifest = 2,
    NuGetPackagesLock = 3,
    OciImageIndex = 4,
}

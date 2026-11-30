namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

public sealed record MaliciousDependencyIdentityExposureSummary(
    string IdentityFingerprint,
    int GrantedCapabilityCount,
    string BindingEvidenceFingerprint,
    string ReachabilityEvidenceClass,
    IReadOnlyList<string> ReachableResourceFingerprints,
    IReadOnlyList<string> ContainmentRecommendations);

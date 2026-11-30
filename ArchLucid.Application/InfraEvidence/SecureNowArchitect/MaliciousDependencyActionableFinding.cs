namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

// Safe for operator surfaces: package coordinates and advisory ids only (no lockfile URLs or secrets).
internal sealed record MaliciousDependencyActionableFinding(
    string Ecosystem,
    string Package,
    string? Version,
    DependencyEvidenceKind EvidenceKind,
    DependencyMatchState State,
    IReadOnlyList<string> AdvisoryIds,
    string EvidenceId,
    DateTimeOffset ObservedAt);

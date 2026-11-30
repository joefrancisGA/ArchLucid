namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

// Caller supplies authorized artifact identity and observation time; JSON is read-only evidence.
internal sealed record DependencyEvidenceArtifact(
    DependencyEvidenceArtifactKind Kind,
    string Json,
    string EvidenceId,
    DateTimeOffset ObservedAt);

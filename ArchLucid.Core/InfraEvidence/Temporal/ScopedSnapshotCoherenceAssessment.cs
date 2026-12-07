namespace ArchLucid.Core.InfraEvidence.Temporal;

public sealed record ScopedSnapshotCoherenceAssessment(
    ScopedSnapshotCoherenceBand Band,
    DateTimeOffset? CommonEffectiveFromUtc,
    DateTimeOffset? CommonEffectiveUntilUtc,
    IReadOnlyList<TemporalRequirement> Unresolved,
    string Reason);
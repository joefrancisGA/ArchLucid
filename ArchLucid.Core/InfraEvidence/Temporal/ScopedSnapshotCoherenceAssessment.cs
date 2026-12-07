namespace ArchLucid.Core.InfraEvidence.Temporal;

/// <param name="Reason">
/// Stable token from <see cref="ScopedSnapshotCoherenceReasons"/> or from temporal intersection reasons.
/// </param>
public sealed record ScopedSnapshotCoherenceAssessment(
    ScopedSnapshotCoherenceBand Band,
    DateTimeOffset? CommonEffectiveFromUtc,
    DateTimeOffset? CommonEffectiveUntilUtc,
    IReadOnlyList<TemporalRequirement> Unresolved,
    string Reason);
namespace ArchLucid.Core.InfraEvidence.Temporal;

/// <summary>Coherence within an explicit scoped snapshot, not a globally atomic cloud inventory.</summary>
public enum ScopedSnapshotCoherenceBand
{
    Unknown = 0,
    Incompatible = 1,
    BoundedConditional = 2,
    Substantiated = 3,
}
namespace ArchLucid.Core.InfraEvidence.Temporal;

/// <summary>When bounded recollection may be attempted without claiming eventual stabilization.</summary>
public static class ScopedSnapshotTemporalReconciliationPolicy
{
    public const string DispositionSupportedWithoutRecollection = "snapshot-coherence-substantiated";

    public const string DispositionRecollectionNotApplicable = "recollection-not-applicable";

    public static bool ShouldAttemptRecollection(ScopedSnapshotCoherenceBand band) =>
        band is ScopedSnapshotCoherenceBand.Unknown
            or ScopedSnapshotCoherenceBand.BoundedConditional
            or ScopedSnapshotCoherenceBand.Incompatible;

    public static bool ShouldAttemptPathRecollection(TemporalAttackPathCompatibilityOutcome outcome) =>
        outcome is TemporalAttackPathCompatibilityOutcome.Unknown
            or TemporalAttackPathCompatibilityOutcome.Incompatible;
}
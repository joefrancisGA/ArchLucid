using ArchLucid.Core.InfraEvidence.Temporal;
using FluentAssertions;

namespace ArchLucid.Core.Tests.InfraEvidence.Temporal;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class ScopedSnapshotTemporalReconciliationPolicyTests
{
    [Fact]
    public void Recollection_skipped_only_for_substantiated_snapshot_coherence()
    {
        ScopedSnapshotTemporalReconciliationPolicy.ShouldAttemptRecollection(ScopedSnapshotCoherenceBand.Substantiated)
            .Should().BeFalse();
        ScopedSnapshotTemporalReconciliationPolicy.ShouldAttemptRecollection(ScopedSnapshotCoherenceBand.Unknown)
            .Should().BeTrue();
        ScopedSnapshotTemporalReconciliationPolicy.ShouldAttemptRecollection(ScopedSnapshotCoherenceBand.BoundedConditional)
            .Should().BeTrue();
        ScopedSnapshotTemporalReconciliationPolicy.ShouldAttemptRecollection(ScopedSnapshotCoherenceBand.Incompatible)
            .Should().BeTrue();
    }

    [Fact]
    public void Path_recollection_follows_compatible_outcome_only()
    {
        ScopedSnapshotTemporalReconciliationPolicy.ShouldAttemptPathRecollection(
                TemporalAttackPathCompatibilityOutcome.Compatible)
            .Should().BeFalse();
        ScopedSnapshotTemporalReconciliationPolicy.ShouldAttemptPathRecollection(
                TemporalAttackPathCompatibilityOutcome.Unknown)
            .Should().BeTrue();
    }
}
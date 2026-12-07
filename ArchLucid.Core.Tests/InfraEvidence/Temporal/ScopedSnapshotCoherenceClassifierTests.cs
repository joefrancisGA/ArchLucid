using ArchLucid.Core.InfraEvidence.Temporal;
using ArchLucid.Core.Scoping;
using FluentAssertions;

namespace ArchLucid.Core.Tests.InfraEvidence.Temporal;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class ScopedSnapshotCoherenceClassifierTests
{
    private static readonly DateTimeOffset Start = new(2026, 6, 1, 12, 0, 0, TimeSpan.Zero);
    private static readonly ProjectSnapshotScopeKey Scope = ProjectSnapshotScopeKey.Create(
        ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()), Guid.NewGuid());
    private static readonly ScopedSnapshotCoherenceClassifier.ScopeCollectionWindow Window =
        new(Start, Start.AddMinutes(30));

    [Fact]
    public void Substantiated_when_source_guarantee_versions_completeness_and_no_collection_skew()
    {
        var left = Contributor("left", effectiveFrom: 5, effectiveUntil: 25, observedMinute: 10, completeness: true);
        var right = Contributor("right", effectiveFrom: 8, effectiveUntil: 22, observedMinute: 12, completeness: true);

        var assessment = ScopedSnapshotCoherenceClassifier.Classify(Scope, Window, sourceConsistencyGuaranteed: true, [left, right]);
        assessment.Band.Should().Be(ScopedSnapshotCoherenceBand.Substantiated);
        assessment.Reason.Should().Be(ScopedSnapshotCoherenceReasons.Substantiated);
        assessment.CommonEffectiveFromUtc.Should().Be(Start.AddMinutes(8));
        assessment.CommonEffectiveUntilUtc.Should().Be(Start.AddMinutes(22));
    }

    [Fact]
    public void Bounded_when_observation_falls_outside_declared_scope_collection_window()
    {
        // Observation minute 25 is inside the contributor's own capture interval but outside the declared scope window.
        var skewed = Contributor("skewed", 0, 30, observedMinute: 25, collectionEndMinute: 30, completeness: true);
        var narrowWindow = new ScopedSnapshotCoherenceClassifier.ScopeCollectionWindow(Start, Start.AddMinutes(20));
        var assessment = ScopedSnapshotCoherenceClassifier.Classify(Scope, narrowWindow, true, [skewed]);
        assessment.Band.Should().Be(ScopedSnapshotCoherenceBand.BoundedConditional);
        assessment.Reason.Should().Be(ScopedSnapshotCoherenceReasons.CollectionObservationSkew);
    }

    [Fact]
    public void Bounded_when_event_completeness_claim_is_missing()
    {
        var incomplete = Contributor("incomplete", 0, 30, observedMinute: 10, completeness: false);
        ScopedSnapshotCoherenceClassifier.Classify(Scope, Window, true, [incomplete]).Reason
            .Should().Be(ScopedSnapshotCoherenceReasons.EventCompletenessNotClaimed);
    }

    [Fact]
    public void Bounded_when_source_consistency_is_not_guaranteed()
    {
        TemporalObservation ready = Contributor("ready", 0, 30, observedMinute: 10, completeness: true);
        ScopedSnapshotCoherenceAssessment assessment =
            ScopedSnapshotCoherenceClassifier.Classify(Scope, Window, sourceConsistencyGuaranteed: false, [ready]);

        assessment.Band.Should().Be(ScopedSnapshotCoherenceBand.BoundedConditional);
        assessment.Reason.Should().Be(ScopedSnapshotCoherenceReasons.SourceConsistencyNotGuaranteed);
    }

    [Fact]
    public void BoundedReason_fallback_when_completeness_and_source_are_claimed_without_skew()
    {
        TemporalObservation ready = Contributor("ready", 0, 30, observedMinute: 10, completeness: true);

        ScopedSnapshotCoherenceClassifier.BoundedReason(
                collectionSkew: false,
                sourceConsistencyGuaranteed: true,
                [ready])
            .Should().Be(ScopedSnapshotCoherenceReasons.ConditionalScopedSnapshot);
    }

    [Fact]
    public void Incompatible_when_proven_validity_intervals_never_overlap()
    {
        var first = Contributor("a", effectiveFrom: 0, effectiveUntil: 10, observedMinute: 5);
        var second = Contributor("b", effectiveFrom: 10, effectiveUntil: 20, observedMinute: 15);
        var assessment = ScopedSnapshotCoherenceClassifier.Classify(Scope, Window, true, [first, second]);
        assessment.Band.Should().Be(ScopedSnapshotCoherenceBand.Incompatible);
    }

    [Fact]
    public void Unknown_when_contributor_subject_is_missing()
    {
        TemporalObservation missingSubject = Contributor("missing-subject", 0, 20, observedMinute: 5) with { Subject = null! };

        ScopedSnapshotCoherenceAssessment assessment =
            ScopedSnapshotCoherenceClassifier.Classify(Scope, Window, true, [missingSubject]);

        assessment.Band.Should().Be(ScopedSnapshotCoherenceBand.Unknown);
        assessment.Reason.Should().Be(ScopedSnapshotCoherenceReasons.InvalidContributors);
    }

    [Fact]
    public void Unknown_when_versions_missing_or_observation_times_cannot_establish_validity()
    {
        var missingVersion = Contributor("missing-version", 0, 20, observedMinute: 5) with { ResourceVersion = null };
        ScopedSnapshotCoherenceClassifier.Classify(Scope, Window, true, [missingVersion]).Band
            .Should().Be(ScopedSnapshotCoherenceBand.Unknown);
    }

    private static TemporalObservation Contributor(
        string key,
        int effectiveFrom,
        int effectiveUntil,
        int observedMinute,
        int collectionEndMinute = 30,
        bool completeness = false)
    {
        var requirement = new TemporalRequirement(Guid.NewGuid(), key);
        return new TemporalObservation(
            Scope,
            requirement,
            "receipt-" + key,
            Start,
            Start.AddMinutes(collectionEndMinute),
            Start.AddMinutes(observedMinute),
            Start.AddMinutes(collectionEndMinute + 1),
            Start.AddMinutes(effectiveFrom),
            Start.AddMinutes(effectiveUntil),
            TimeSpan.Zero,
            "version-" + key,
            ContinuityVerified: true,
            EventCompletenessClaimed: completeness);
    }
}
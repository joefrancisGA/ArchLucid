using ArchLucid.Core.Scoping;

namespace ArchLucid.Core.InfraEvidence.Temporal;

/// <summary>
/// Classifies whether contributors observed inside one explicit collection scope substantiate a joint snapshot,
/// without inferring persistence from capture time alone or absence of events.
/// </summary>
public static class ScopedSnapshotCoherenceClassifier
{
    public sealed record ScopeCollectionWindow(DateTimeOffset CollectionStartedUtc, DateTimeOffset CollectionEndedUtc);

    public static ScopedSnapshotCoherenceAssessment Classify(
        ProjectSnapshotScopeKey scope,
        ScopeCollectionWindow collectionWindow,
        bool sourceConsistencyGuaranteed,
        IReadOnlyList<TemporalObservation> contributors)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(collectionWindow);
        ArgumentNullException.ThrowIfNull(contributors);

        if (collectionWindow.CollectionStartedUtc.Offset != TimeSpan.Zero ||
            collectionWindow.CollectionEndedUtc.Offset != TimeSpan.Zero ||
            collectionWindow.CollectionStartedUtc > collectionWindow.CollectionEndedUtc)
            return new(ScopedSnapshotCoherenceBand.Unknown, null, null, [], "invalid-collection-window");

        if (contributors.Count is 0 or > TemporalEvidenceLimits.MaximumRequirements ||
            contributors.Any(o => o is null || o.Scope != scope))
            return new(ScopedSnapshotCoherenceBand.Unknown, null, null, [], "invalid-contributors");

        var subjects = contributors.Select(o => o.Subject).ToArray();
        if (subjects.Distinct().Count() != subjects.Length)
            return new(ScopedSnapshotCoherenceBand.Unknown, null, null, subjects, "ambiguous-contributor-subjects");

        var intersection = TemporalEvidenceIntersection.Assess(scope, subjects, contributors);
        if (intersection.Status == TemporalIntersectionOutcome.Incompatible)
            return new(ScopedSnapshotCoherenceBand.Incompatible, null, null, intersection.Unresolved,
                intersection.Reason);

        if (intersection.Status == TemporalIntersectionOutcome.Unknown)
            return new(ScopedSnapshotCoherenceBand.Unknown, null, null, intersection.Unresolved, intersection.Reason);

        bool collectionSkew = contributors.Any(ObservedOutsideDeclaredCollectionWindow);
        bool substantiationReady = sourceConsistencyGuaranteed &&
            contributors.All(o => o.EventCompletenessClaimed &&
                TemporalEvidenceIntersection.TryWindow(o, out _, out _));

        if (substantiationReady && !collectionSkew)
            return new(ScopedSnapshotCoherenceBand.Substantiated, intersection.CommonFromUtc,
                intersection.CommonUntilUtc, [], "substantiated-scoped-snapshot-coherence");

        return new(ScopedSnapshotCoherenceBand.BoundedConditional, intersection.CommonFromUtc,
            intersection.CommonUntilUtc, [], BoundedReason(collectionSkew, sourceConsistencyGuaranteed, contributors));
    }

    private static bool ObservedOutsideDeclaredCollectionWindow(TemporalObservation observation)
    {
        TimeSpan tolerance = observation.ClockUncertainty;
        DateTimeOffset earliest = observation.CollectionStartedUtc - tolerance;
        DateTimeOffset latest = observation.CollectionEndedUtc + tolerance;
        return observation.ObservedUtc < earliest || observation.ObservedUtc > latest;
    }

    private static string BoundedReason(
        bool collectionSkew,
        bool sourceConsistencyGuaranteed,
        IReadOnlyList<TemporalObservation> contributors)
    {
        if (collectionSkew)
            return "bounded:collection-observation-skew";
        if (!sourceConsistencyGuaranteed)
            return "bounded:source-consistency-not-guaranteed";
        if (contributors.Any(o => !o.EventCompletenessClaimed))
            return "bounded:event-completeness-not-claimed";
        return "bounded:conditional-scoped-snapshot-coherence";
    }
}
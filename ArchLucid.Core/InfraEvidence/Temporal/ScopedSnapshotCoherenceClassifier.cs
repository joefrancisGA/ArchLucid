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
            return new(ScopedSnapshotCoherenceBand.Unknown, null, null, [], ScopedSnapshotCoherenceReasons.InvalidCollectionWindow);

        if (contributors.Count is 0 or > TemporalEvidenceLimits.MaximumRequirements ||
            contributors.Any(o => o is null || o.Scope != scope || o.Subject is null))
            return new(ScopedSnapshotCoherenceBand.Unknown, null, null, [], ScopedSnapshotCoherenceReasons.InvalidContributors);

        var subjects = contributors.Select(o => o.Subject).ToArray();
        if (subjects.Distinct().Count() != subjects.Length)
            return new(ScopedSnapshotCoherenceBand.Unknown, null, null, subjects, ScopedSnapshotCoherenceReasons.AmbiguousContributorSubjects);

        var intersection = TemporalEvidenceIntersection.Assess(scope, subjects, contributors);
        if (intersection.Status == TemporalIntersectionOutcome.Incompatible)
            return new(ScopedSnapshotCoherenceBand.Incompatible, null, null, intersection.Unresolved,
                intersection.Reason);

        if (intersection.Status == TemporalIntersectionOutcome.Unknown)
            return new(ScopedSnapshotCoherenceBand.Unknown, null, null, intersection.Unresolved, intersection.Reason);

        // Skew is against the declared scope collection window, not each contributor's own capture interval.
        bool collectionSkew = contributors.Any(o => ObservedOutsideDeclaredCollectionWindow(o, collectionWindow));
        bool substantiationReady = sourceConsistencyGuaranteed &&
            contributors.All(o => o.EventCompletenessClaimed &&
                TemporalEvidenceIntersection.TryWindow(o, out _, out _));

        if (substantiationReady && !collectionSkew)
            return new(ScopedSnapshotCoherenceBand.Substantiated, intersection.CommonFromUtc,
                intersection.CommonUntilUtc, [], ScopedSnapshotCoherenceReasons.Substantiated);

        return new(ScopedSnapshotCoherenceBand.BoundedConditional, intersection.CommonFromUtc,
            intersection.CommonUntilUtc, [], BoundedReason(collectionSkew, sourceConsistencyGuaranteed, contributors));
    }

    private static bool ObservedOutsideDeclaredCollectionWindow(
        TemporalObservation observation,
        ScopeCollectionWindow collectionWindow)
    {
        TimeSpan tolerance = observation.ClockUncertainty;
        DateTimeOffset earliest = collectionWindow.CollectionStartedUtc - tolerance;
        DateTimeOffset latest = collectionWindow.CollectionEndedUtc + tolerance;
        return observation.ObservedUtc < earliest || observation.ObservedUtc > latest;
    }

    /// <summary>
    /// Selects the bounded reason token. The final fallback is retained for future guards that keep
    /// a coherent intersection while still withholding full substantiation.
    /// </summary>
    internal static string BoundedReason(
        bool collectionSkew,
        bool sourceConsistencyGuaranteed,
        IReadOnlyList<TemporalObservation> contributors)
    {
        if (collectionSkew)
            return ScopedSnapshotCoherenceReasons.CollectionObservationSkew;

        if (!sourceConsistencyGuaranteed)
            return ScopedSnapshotCoherenceReasons.SourceConsistencyNotGuaranteed;

        if (contributors.Any(o => !o.EventCompletenessClaimed))
            return ScopedSnapshotCoherenceReasons.EventCompletenessNotClaimed;

        return ScopedSnapshotCoherenceReasons.ConditionalScopedSnapshot;
    }
}
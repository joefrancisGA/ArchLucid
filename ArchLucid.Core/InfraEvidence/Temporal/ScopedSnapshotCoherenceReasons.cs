namespace ArchLucid.Core.InfraEvidence.Temporal;

/// <summary>Stable reason tokens for <see cref="ScopedSnapshotCoherenceAssessment.Reason"/>.</summary>
public static class ScopedSnapshotCoherenceReasons
{
    public const string InvalidCollectionWindow = "invalid-collection-window";
    public const string InvalidContributors = "invalid-contributors";
    public const string AmbiguousContributorSubjects = "ambiguous-contributor-subjects";
    public const string Substantiated = "substantiated-scoped-snapshot-coherence";
    public const string CollectionObservationSkew = "bounded:collection-observation-skew";
    public const string SourceConsistencyNotGuaranteed = "bounded:source-consistency-not-guaranteed";
    public const string EventCompletenessNotClaimed = "bounded:event-completeness-not-claimed";
    public const string ConditionalScopedSnapshot = "bounded:conditional-scoped-snapshot-coherence";
}

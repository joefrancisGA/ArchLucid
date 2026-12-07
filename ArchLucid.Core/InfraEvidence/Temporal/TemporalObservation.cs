using ArchLucid.Core.Scoping;

namespace ArchLucid.Core.InfraEvidence.Temporal;

/// <summary>Timing facts attached to an already authorized evidence assertion, not a new source of authority.</summary>
public sealed record TemporalObservation(
    ProjectSnapshotScopeKey Scope,
    TemporalRequirement Subject,
    string EvidenceId,
    DateTimeOffset CollectionStartedUtc,
    DateTimeOffset CollectionEndedUtc,
    DateTimeOffset ObservedUtc,
    DateTimeOffset IngestedUtc,
    DateTimeOffset? EffectiveFromUtc,
    DateTimeOffset? EffectiveUntilUtc,
    TimeSpan ClockUncertainty,
    string? ResourceVersion,
    bool ContinuityVerified,
    bool EventCompletenessClaimed = false);
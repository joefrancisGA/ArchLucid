using ArchLucid.Core.InfraEvidence.Temporal;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.InfraEvidence.Temporal;

/// <summary>Timing facts attached to an already authorized evidence assertion, not a new source of authority.</summary>
internal static class TemporalEvidence
{
    internal const int MaximumRequirements = TemporalEvidenceLimits.MaximumRequirements;

    internal enum Outcome { Unknown, Incompatible, Coherent }

    internal sealed record Requirement(Guid ResourceId, string AssertionKey)
    {
        internal TemporalRequirement ToCore() => new(ResourceId, AssertionKey);
    }

    internal sealed record Observation(
        ProjectSnapshotScopeKey Scope,
        Requirement Subject,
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
        bool EventCompletenessClaimed = false)
    {
        internal TemporalObservation ToCore() => new(
            Scope,
            Subject.ToCore(),
            EvidenceId,
            CollectionStartedUtc,
            CollectionEndedUtc,
            ObservedUtc,
            IngestedUtc,
            EffectiveFromUtc,
            EffectiveUntilUtc,
            ClockUncertainty,
            ResourceVersion,
            ContinuityVerified,
            EventCompletenessClaimed);
    }

    internal sealed record Assessment(Outcome Status, DateTimeOffset? CommonFromUtc, DateTimeOffset? CommonUntilUtc,
        IReadOnlyList<Requirement> Unresolved, string Reason);

    internal static Assessment Assess(ProjectSnapshotScopeKey scope, IReadOnlyList<Requirement> required,
        IReadOnlyList<Observation> observations)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(required);
        ArgumentNullException.ThrowIfNull(observations);

        TemporalRequirement[] coreRequired = required.Select(r => r.ToCore()).ToArray();
        TemporalObservation[] coreObservations = observations.Select(o => o.ToCore()).ToArray();
        TemporalIntersectionAssessment core = TemporalEvidenceIntersection.Assess(scope, coreRequired, coreObservations);
        Requirement[] unresolved = core.Unresolved.Select(r => new Requirement(r.ResourceId, r.AssertionKey)).ToArray();
        return new(Map(core.Status), core.CommonFromUtc, core.CommonUntilUtc, unresolved, core.Reason);
    }

    private static Outcome Map(TemporalIntersectionOutcome status) => status switch
    {
        TemporalIntersectionOutcome.Coherent => Outcome.Coherent,
        TemporalIntersectionOutcome.Incompatible => Outcome.Incompatible,
        _ => Outcome.Unknown,
    };
}
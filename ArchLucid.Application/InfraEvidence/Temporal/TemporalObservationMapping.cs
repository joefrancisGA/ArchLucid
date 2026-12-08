using ArchLucid.Core.InfraEvidence.Temporal;

using static ArchLucid.Application.InfraEvidence.Temporal.TemporalEvidence;

namespace ArchLucid.Application.InfraEvidence.Temporal;

internal static class TemporalObservationMapping
{
    internal static Observation FromCore(TemporalObservation observation)
    {
        ArgumentNullException.ThrowIfNull(observation);

        return new Observation(
            observation.Scope,
            new Requirement(observation.Subject.ResourceId, observation.Subject.AssertionKey),
            observation.EvidenceId,
            observation.CollectionStartedUtc,
            observation.CollectionEndedUtc,
            observation.ObservedUtc,
            observation.IngestedUtc,
            observation.EffectiveFromUtc,
            observation.EffectiveUntilUtc,
            observation.ClockUncertainty,
            observation.ResourceVersion,
            observation.ContinuityVerified,
            observation.EventCompletenessClaimed);
    }

    internal static Observation[] FromCore(IReadOnlyList<TemporalObservation> observations) =>
        observations.Select(FromCore).ToArray();
}
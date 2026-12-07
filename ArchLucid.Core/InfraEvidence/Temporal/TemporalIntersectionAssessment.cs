namespace ArchLucid.Core.InfraEvidence.Temporal;

public sealed record TemporalIntersectionAssessment(
    TemporalIntersectionOutcome Status,
    DateTimeOffset? CommonFromUtc,
    DateTimeOffset? CommonUntilUtc,
    IReadOnlyList<TemporalRequirement> Unresolved,
    string Reason);
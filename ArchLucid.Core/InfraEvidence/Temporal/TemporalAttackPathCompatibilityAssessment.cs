namespace ArchLucid.Core.InfraEvidence.Temporal;

public sealed record TemporalAttackPathCompatibilityAssessment(
    TemporalAttackPathCompatibilityOutcome Outcome,
    DateTimeOffset? CommonEffectiveFromUtc,
    DateTimeOffset? CommonEffectiveUntilUtc,
    IReadOnlyList<TemporalRequirement> Unresolved,
    string Reason);
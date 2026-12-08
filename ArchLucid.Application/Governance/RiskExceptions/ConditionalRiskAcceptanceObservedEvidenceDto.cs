namespace ArchLucid.Application.Governance;

/// <summary>Public FND-138 observed-evidence projection for hosts and evaluators.</summary>
public sealed record ConditionalRiskAcceptanceObservedEvidenceDto(
    IReadOnlyList<string> Surface,
    int Risk,
    IReadOnlyList<bool> ControlObservations,
    int? ControlValidUntilTick = null);
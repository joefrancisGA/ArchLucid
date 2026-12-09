namespace ArchLucid.Contracts.InfraEvidence;

public sealed class ProposedStateWhatIfResult
{
    public const string DefaultNonAppliedDisclaimer =
        "Proposed-state comparison only; Azure and the observed snapshot were not mutated.";

    public string NonAppliedDisclaimer { get; init; } = DefaultNonAppliedDisclaimer;

    public IReadOnlyList<ProposedStateWhatIfDimensionDelta> Deltas
    {
        get;
        init;
    } = [];

    public ProposedStateWhatIfOperationalSummary? Operational
    {
        get;
        init;
    }

    public ProposedStateWhatIfPrivilegeSummary? Privilege
    {
        get;
        init;
    }
}
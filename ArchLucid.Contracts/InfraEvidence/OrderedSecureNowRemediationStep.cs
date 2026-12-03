namespace ArchLucid.Contracts.InfraEvidence;

/// <summary>One simulated advisory cut in an ordered remediation sequence (TB-2410).</summary>
public sealed class OrderedSecureNowRemediationStep
{
    public const string DefaultSimulationDisclaimer =
        "Simulated path reduction only; this cut was not applied or validated in Azure.";
    public int StepIndex
    {
        get;
        init;
    }

    public string CutKey
    {
        get;
        init;
    } = string.Empty;

    public string CutKind
    {
        get;
        init;
    } = string.Empty;

    public int PathsCollapsedCount
    {
        get;
        init;
    }

    public IReadOnlyList<Guid> CollapsedPathIds
    {
        get;
        init;
    } = [];

    public IReadOnlyList<string> EvidenceReferences
    {
        get;
        init;
    } = [];

    public string OperationalCostClass
    {
        get;
        init;
    } = string.Empty;

    public int RemainingPathCountAfterStep
    {
        get;
        init;
    }

    /// <summary>Buyer-facing honesty: simulated reduction only.</summary>
    public string SimulationDisclaimer { get; init; } = DefaultSimulationDisclaimer;
}
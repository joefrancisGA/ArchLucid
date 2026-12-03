namespace ArchLucid.Contracts.InfraEvidence;

public sealed class SecureNowContingencyStep
{
    public const string DefaultSimulationDisclaimer =
        "Simulated loss only; the hypothesized asset was not removed or validated in Azure.";

    public int StepIndex
    {
        get;
        init;
    }

    public string Kind
    {
        get;
        init;
    } = string.Empty;

    public string NodeIdPattern
    {
        get;
        init;
    } = string.Empty;

    public int PathsRemovedCount
    {
        get;
        init;
    }

    public IReadOnlyList<Guid> RemovedPathIds
    {
        get;
        init;
    } = [];

    public int RemainingPathCountAfterStep
    {
        get;
        init;
    }

    public string SimulationDisclaimer { get; init; } = DefaultSimulationDisclaimer;
}
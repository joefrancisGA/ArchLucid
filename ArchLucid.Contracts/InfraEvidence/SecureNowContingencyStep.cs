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

    // Strongly-typed alternative to `Kind` for consumers that want a stable API surface.
    // Nullable to preserve forward compatibility and to avoid forcing all producers to set it immediately.
    public SecureNowContingencyKind? KindTyped
    {
        get;
        init;
    }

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
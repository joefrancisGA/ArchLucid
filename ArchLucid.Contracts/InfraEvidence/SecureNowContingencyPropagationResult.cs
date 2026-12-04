namespace ArchLucid.Contracts.InfraEvidence;

/// <summary>Outcome of simulating one or more contingency losses over ranked paths (TB-2413).</summary>
public sealed class SecureNowContingencyPropagationResult
{
    public string RuleVersion
    {
        get;
        init;
    } = "SA13-contingency-v1";

    public int InitialPathCount
    {
        get;
        init;
    }

    public int RemainingPathCount
    {
        get;
        init;
    }

    public IReadOnlyList<SecureNowContingencyStep> Steps
    {
        get;
        init;
    } = [];
}
namespace ArchLucid.Contracts.InfraEvidence;

/// <summary>One simulated infrastructure loss premise (never applied to Azure).</summary>
public sealed class SecureNowContingencyHypothesis
{
    public SecureNowContingencyKind Kind
    {
        get;
        init;
    }

    public string NodeIdPattern
    {
        get;
        init;
    } = string.Empty;

    public int Depth
    {
        get;
        init;
    } = 1;
}
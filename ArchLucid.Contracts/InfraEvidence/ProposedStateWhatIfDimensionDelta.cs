namespace ArchLucid.Contracts.InfraEvidence;

public sealed class ProposedStateWhatIfDimensionDelta
{
    public string Dimension
    {
        get;
        init;
    } = string.Empty;

    public int ObservedPathCount
    {
        get;
        init;
    }

    public int ProposedPathCount
    {
        get;
        init;
    }

    public string ChangedPremise
    {
        get;
        init;
    } = string.Empty;

    public string Limitation
    {
        get;
        init;
    } = string.Empty;
}
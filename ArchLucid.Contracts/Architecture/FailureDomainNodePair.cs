namespace ArchLucid.Contracts.Architecture;

public sealed class FailureDomainNodePair
{
    public string PrimaryNodeId
    {
        get;
        set;
    } = string.Empty;

    public string StandbyNodeId
    {
        get;
        set;
    } = string.Empty;
}
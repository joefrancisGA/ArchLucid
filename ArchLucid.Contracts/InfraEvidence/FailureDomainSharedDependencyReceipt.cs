namespace ArchLucid.Contracts.InfraEvidence;

public sealed class FailureDomainSharedDependencyReceipt
{
    public string Kind
    {
        get;
        set;
    } = string.Empty;

    public string DependencyId
    {
        get;
        set;
    } = string.Empty;
}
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

    /// <summary><c>confirmed</c> when both routes have observed-fact edges; otherwise <c>hypothesis</c>.</summary>
    public string ProvenanceBasis
    {
        get;
        set;
    } = "hypothesis";
}
namespace ArchLucid.Contracts.InfraEvidence;

/// <summary>Snapshot-derived AI workload identity binding row (FND-186 list API).</summary>
public sealed class AzureAiWorkloadIdentityBindingSummary
{
    public string AzureResourceId
    {
        get;
        set;
    } = string.Empty;

    public string AiWorkloadKind
    {
        get;
        set;
    } = string.Empty;

    public bool HasIdentityBinding
    {
        get;
        set;
    }

    public string? IdentityAzureResourceId
    {
        get;
        set;
    }

    public string? IdentityBindingProvenance
    {
        get;
        set;
    }
}
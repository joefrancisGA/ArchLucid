namespace ArchLucid.Persistence.InfraEvidence;

/// <summary>Stored AI workload identity binding row for a snapshot (FND-186 optional).</summary>
public sealed class AzureAiWorkloadIdentityBindingRecord
{
    public string WorkloadAzureResourceId
    {
        get;
        init;
    } = string.Empty;

    public string AiWorkloadKind
    {
        get;
        init;
    } = string.Empty;

    public bool HasIdentityBinding
    {
        get;
        init;
    }

    public string? IdentityAzureResourceId
    {
        get;
        init;
    }

    public string? IdentityBindingProvenance
    {
        get;
        init;
    }

    public IReadOnlyList<string> EntraDirectGroupNodeIds
    {
        get;
        init;
    } = [];
}
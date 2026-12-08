using ArchLucid.Core.InfraEvidence;

namespace ArchLucid.Core.Persistence.ApplicationPorts.InfraEvidence;

/// <summary>Materialized AI workload identity binding row written at inventory materialize (FND-186 optional).</summary>
public sealed class AzureAiWorkloadIdentityBindingWrite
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

    public ProvenanceKind? BindingProvenance
    {
        get;
        init;
    }
}
using ArchLucid.Core.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

public sealed class AzureAiWorkloadIdentityBinding
{
    public AzureAiWorkloadRecord Workload
    {
        get;
        init;
    } = null!;

    public bool HasIdentityBinding
    {
        get;
        init;
    }

    /// <summary>Principal node id or managed identity ARM id bound to the workload.</summary>
    public string? IdentityNodeId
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
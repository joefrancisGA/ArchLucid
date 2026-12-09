namespace ArchLucid.Contracts.InfraEvidence;

/// <summary>Snapshot-derived AI workload classification and identity binding (FND-185 / FND-186).</summary>
public sealed class CloudResourceAiWorkloadExposureSection
{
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

    /// <summary>Managed identity or principal node id when <see cref="HasIdentityBinding"/> is true.</summary>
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

    /// <summary>Direct Entra group node ids when fail-soft group-membership companion edges exist on the snapshot.</summary>
    public IReadOnlyList<string>? EntraDirectGroupNodeIds
    {
        get;
        set;
    }
}
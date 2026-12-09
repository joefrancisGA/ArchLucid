namespace ArchLucid.Contracts.InfraEvidence;

public sealed class CloudResourceSummary
{
    public Guid CloudResourceId
    {
        get;
        set;
    }

    public string ExternalResourceId
    {
        get;
        set;
    } = string.Empty;

    public string? DisplayName
    {
        get;
        set;
    }

    public string? ResourceType
    {
        get;
        set;
    }

    /// <summary>Classified AI workload kind when <see cref="ResourceType"/> maps to FND-185 catalog; otherwise null.</summary>
    public string? AiWorkloadKind
    {
        get;
        set;
    }

    public string? ResourceGroup
    {
        get;
        set;
    }

    public string? Region
    {
        get;
        set;
    }

    public DateTime LastSeenUtc
    {
        get;
        set;
    }

    public CloudResourceExplorerWorkCounts? WorkCounts
    {
        get;
        set;
    }
}

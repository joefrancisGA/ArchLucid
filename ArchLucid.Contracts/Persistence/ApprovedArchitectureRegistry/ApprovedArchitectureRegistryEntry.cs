namespace ArchLucid.Contracts.Persistence.ApprovedArchitectureRegistry;

/// <summary>
///     Tenant-authored golden-path technology entry that findings can reference via
///     <c>approvedArchitectureRegistryEntryId</c> in finding properties.
/// </summary>
public sealed class ApprovedArchitectureRegistryEntry
{
    public Guid EntryId
    {
        get;
        set;
    }

    public Guid TenantId
    {
        get;
        set;
    }

    public Guid WorkspaceId
    {
        get;
        set;
    }

    public Guid ProjectId
    {
        get;
        set;
    }

    public string DisplayName
    {
        get;
        set;
    } = string.Empty;

    public string? Summary
    {
        get;
        set;
    }

    public string TechnologyName
    {
        get;
        set;
    } = string.Empty;

    public ApprovedArchitectureRegistryEntryStatus Status
    {
        get;
        set;
    }

    public DateTime CreatedUtc
    {
        get;
        set;
    }

    public DateTime UpdatedUtc
    {
        get;
        set;
    }
}

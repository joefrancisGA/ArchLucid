namespace ArchLucid.Persistence.Data.Repositories;

/// <summary>Dapper row-shape for <c>dbo.ApprovedArchitectureRegistryEntries</c>.</summary>
internal sealed class ApprovedArchitectureRegistryEntryRow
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

    public string Status
    {
        get;
        set;
    } = string.Empty;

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

namespace ArchLucid.Api.Models.ApprovedArchitectureRegistry;

public sealed class ApprovedArchitectureRegistryEntryResponse
{
    public string EntryId
    {
        get;
        set;
    } = string.Empty;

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

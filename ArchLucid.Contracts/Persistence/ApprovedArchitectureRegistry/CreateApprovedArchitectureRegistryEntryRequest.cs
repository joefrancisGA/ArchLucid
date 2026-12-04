namespace ArchLucid.Contracts.Persistence.ApprovedArchitectureRegistry;

/// <summary>Request body for creating an approved-architecture registry entry.</summary>
public sealed class CreateApprovedArchitectureRegistryEntryRequest
{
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
}

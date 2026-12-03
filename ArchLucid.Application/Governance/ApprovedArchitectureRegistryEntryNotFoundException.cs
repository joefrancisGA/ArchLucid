namespace ArchLucid.Application.Governance;

/// <summary>Thrown when a scoped approved-architecture registry entry cannot be found.</summary>
public sealed class ApprovedArchitectureRegistryEntryNotFoundException : Exception
{
    public ApprovedArchitectureRegistryEntryNotFoundException(Guid entryId)
        : base($"Approved architecture registry entry '{entryId:D}' was not found.")
    {
        EntryId = entryId;
    }

    public Guid EntryId
    {
        get;
    }
}

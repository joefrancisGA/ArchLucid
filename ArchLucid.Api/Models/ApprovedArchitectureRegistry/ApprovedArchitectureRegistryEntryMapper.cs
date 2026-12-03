using ArchLucid.Contracts.Persistence.ApprovedArchitectureRegistry;

namespace ArchLucid.Api.Models.ApprovedArchitectureRegistry;

public static class ApprovedArchitectureRegistryEntryMapper
{
    public static ApprovedArchitectureRegistryEntryResponse ToResponse(ApprovedArchitectureRegistryEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);

        return new ApprovedArchitectureRegistryEntryResponse
        {
            EntryId = entry.EntryId.ToString("D"),
            DisplayName = entry.DisplayName,
            Summary = entry.Summary,
            TechnologyName = entry.TechnologyName,
            Status = entry.Status.ToString(),
            CreatedUtc = entry.CreatedUtc,
            UpdatedUtc = entry.UpdatedUtc,
        };
    }
}

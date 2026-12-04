using ArchLucid.Contracts.Persistence.ApprovedArchitectureRegistry;

namespace ArchLucid.Api.Models.ApprovedArchitectureRegistry;

public sealed class ApprovedArchitectureRegistryListResponse
{
    public IReadOnlyList<ApprovedArchitectureRegistryEntryResponse> Entries
    {
        get;
        set;
    } = [];
}

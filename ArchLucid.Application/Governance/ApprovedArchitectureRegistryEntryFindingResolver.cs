using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Persistence.ApprovedArchitectureRegistry;

namespace ArchLucid.Application.Governance;

/// <summary>
///     Resolves a finding property reference to a tenant-scoped approved-architecture registry entry when present.
/// </summary>
public static class ApprovedArchitectureRegistryEntryFindingResolver
{
    public static ApprovedArchitectureRegistryEntry? Resolve(
        Finding finding,
        IReadOnlyList<ApprovedArchitectureRegistryEntry> tenantEntries)
    {
        ArgumentNullException.ThrowIfNull(finding);
        ArgumentNullException.ThrowIfNull(tenantEntries);

        if (!finding.Properties.TryGetValue(FindingPropertyKeys.ApprovedArchitectureRegistryEntryId, out string? raw)
            || string.IsNullOrWhiteSpace(raw))
            return null;

        if (!Guid.TryParse(raw.Trim(), out Guid entryId))
            return null;

        foreach (ApprovedArchitectureRegistryEntry entry in tenantEntries)
        {
            if (entry.EntryId == entryId)
                return entry;
        }

        return null;
    }
}

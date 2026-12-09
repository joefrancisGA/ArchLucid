using ArchLucid.Application.Runs;
using ArchLucid.Persistence.Models;

namespace ArchLucid.Application.Governance.AgenticAiMcp;

/// <summary>Resolves the Azure extractor package id pinned on a run header for inventory lookups.</summary>
public static class AgenticAiMcpRunAzureEvidencePackageResolver
{
    public static Guid? TryGetAzureEvidencePackageId(RunRecord? run)
    {
        if (run is null || string.IsNullOrWhiteSpace(run.PinnedEvidencePackagePinsJson))
            return null;

        if (!RunHeaderPinDeserializer.TryDeserializeEvidenceRows(
                run.PinnedEvidencePackagePinsJson,
                out PinnedEvidencePackageRow[] rows))
        {
            return null;
        }

        foreach (PinnedEvidencePackageRow row in rows)
        {
            if (!string.Equals(row.Provider, RunEvidencePackagePinService.AzureProvider, StringComparison.Ordinal))
                continue;

            if (row.PackageId == Guid.Empty)
                continue;

            return row.PackageId;
        }

        return null;
    }
}
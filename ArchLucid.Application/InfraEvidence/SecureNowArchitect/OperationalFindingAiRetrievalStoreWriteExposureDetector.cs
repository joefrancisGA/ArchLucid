using ArchLucid.Core.InfraEvidence;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

/// <summary>Detects operational findings tagged as AI retrieval store write exposure (FND-188).</summary>
public static class OperationalFindingAiRetrievalStoreWriteExposureDetector
{
    public static bool IsTagged(
        OperationalSecurityFindingRecord finding,
        IReadOnlyList<OperationalSecurityFindingMetadataRecord> metadata)
    {
        ArgumentNullException.ThrowIfNull(finding);
        ArgumentNullException.ThrowIfNull(metadata);

        foreach (OperationalSecurityFindingMetadataRecord row in metadata)
        {
            if (!string.Equals(row.MetadataKey, SecureNowArchitectConstants.AiRetrievalStoreWriteExposureMetadataKey, StringComparison.Ordinal))
            {
                continue;
            }

            if (string.Equals(row.MetadataValue, "true", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        string? title = finding.Title;

        if (string.IsNullOrWhiteSpace(title))
        {
            return false;
        }

        return title.Trim().StartsWith("Retrieval store write exposure:", StringComparison.OrdinalIgnoreCase);
    }
}
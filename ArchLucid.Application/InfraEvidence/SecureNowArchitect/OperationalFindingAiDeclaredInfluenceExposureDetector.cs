using ArchLucid.Core.InfraEvidence;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

/// <summary>Detects operational findings tagged as declared untrusted influence exposure (FND-190).</summary>
public static class OperationalFindingAiDeclaredInfluenceExposureDetector
{
    public static bool IsTagged(
        OperationalSecurityFindingRecord finding,
        IReadOnlyList<OperationalSecurityFindingMetadataRecord> metadata)
    {
        ArgumentNullException.ThrowIfNull(finding);
        ArgumentNullException.ThrowIfNull(metadata);

        foreach (OperationalSecurityFindingMetadataRecord row in metadata)
        {
            if (!string.Equals(
                    row.MetadataKey,
                    SecureNowArchitectConstants.AiDeclaredInfluenceExposureMetadataKey,
                    StringComparison.Ordinal))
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

        return title.Trim().StartsWith("Declared influence exposure:", StringComparison.OrdinalIgnoreCase);
    }
}
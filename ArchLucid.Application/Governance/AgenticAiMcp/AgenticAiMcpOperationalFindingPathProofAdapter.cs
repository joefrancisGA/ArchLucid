using ArchLucid.Core.InfraEvidence;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.Governance.AgenticAiMcp;

/// <summary>Adapts persisted operational security findings into AI-06 path-proof inputs.</summary>
public static class AgenticAiMcpOperationalFindingPathProofAdapter
{
    public static IReadOnlyList<AgenticAiMcpSecureNowPathRuleProofFinding> Adapt(
        IReadOnlyList<OperationalSecurityFindingRecord> findings,
        IReadOnlyDictionary<Guid, IReadOnlyList<OperationalSecurityFindingMetadataRecord>> metadataByFindingId)
    {
        ArgumentNullException.ThrowIfNull(findings);
        ArgumentNullException.ThrowIfNull(metadataByFindingId);

        List<AgenticAiMcpSecureNowPathRuleProofFinding> adapted = new(findings.Count);

        foreach (OperationalSecurityFindingRecord finding in findings)
        {
            if (finding is null)
                continue;

            if (finding.Status is not OperationalSecurityFindingStatus.Open
                and not OperationalSecurityFindingStatus.Recurred)
            {
                continue;
            }

            if (!metadataByFindingId.TryGetValue(finding.FindingId, out IReadOnlyList<OperationalSecurityFindingMetadataRecord>? metadataRows))
                continue;

            Dictionary<string, string> metadata = new(StringComparer.Ordinal);

            foreach (OperationalSecurityFindingMetadataRecord row in metadataRows)
            {
                if (string.IsNullOrWhiteSpace(row.MetadataKey) || string.IsNullOrWhiteSpace(row.MetadataValue))
                    continue;

                metadata[row.MetadataKey.Trim()] = row.MetadataValue.Trim();
            }

            if (metadata.Count == 0 && finding.PathId is null)
                continue;

            adapted.Add(new AgenticAiMcpSecureNowPathRuleProofFinding
            {
                PathId = finding.PathId,
                PolicyRuleId = finding.ControlId,
                Metadata = metadata,
            });
        }

        return adapted;
    }

    public static bool ReadContentSafetyEnabledFromInventory(
        IReadOnlyDictionary<string, string>? cognitiveAccountProperties)
    {
        if (cognitiveAccountProperties is null)
            return false;

        foreach (string key in new[] { "contentSafety.enabled", "properties.contentSafety.enabled" })
        {
            if (!cognitiveAccountProperties.TryGetValue(key, out string? value))
                continue;

            if (string.Equals(value, "true", StringComparison.OrdinalIgnoreCase)
                || string.Equals(value, "enabled", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }
}
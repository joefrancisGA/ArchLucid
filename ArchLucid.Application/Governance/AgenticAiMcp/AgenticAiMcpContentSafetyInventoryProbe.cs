using ArchLucid.Core.InfraEvidence;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.Governance.AgenticAiMcp;

/// <summary>
///     Detects Azure Content Safety configuration on Cognitive Services accounts from inventory snapshot properties.
///     Used only to enforce <c>configurationEvidenceAloneInsufficient</c> on AI-06 path rules (e.g. agent-gate-003).
/// </summary>
public static class AgenticAiMcpContentSafetyInventoryProbe
{
    private const string CognitiveServicesAccountsType = "Microsoft.CognitiveServices/accounts";

    public static bool IsAnyCognitiveAccountContentSafetyEnabled(AzureInventorySnapshotDetailReadModel? snapshotDetail)
    {
        if (snapshotDetail is null)
            return false;

        HashSet<Guid> cognitiveResourceRowIds = [];

        foreach (AzureInventoryResourceRecord resource in snapshotDetail.Resources)
        {
            if (string.IsNullOrWhiteSpace(resource.ResourceType))
                continue;

            if (!resource.ResourceType.Contains(CognitiveServicesAccountsType, StringComparison.OrdinalIgnoreCase))
                continue;

            cognitiveResourceRowIds.Add(resource.ResourceRowId);
        }

        if (cognitiveResourceRowIds.Count == 0)
            return false;

        Dictionary<Guid, Dictionary<string, string>> propertiesByResourceRowId = new();

        foreach (AzureInventoryResourcePropertyReadModel property in snapshotDetail.Properties)
        {
            if (!cognitiveResourceRowIds.Contains(property.ResourceRowId))
                continue;

            if (string.IsNullOrWhiteSpace(property.PropertyKey))
                continue;

            if (!propertiesByResourceRowId.TryGetValue(property.ResourceRowId, out Dictionary<string, string>? map))
            {
                map = new Dictionary<string, string>(StringComparer.Ordinal);
                propertiesByResourceRowId[property.ResourceRowId] = map;
            }

            map[property.PropertyKey.Trim()] = property.PropertyValue?.Trim() ?? string.Empty;
        }

        foreach (Dictionary<string, string> cognitiveProperties in propertiesByResourceRowId.Values)
        {
            if (AgenticAiMcpOperationalFindingPathProofAdapter.ReadContentSafetyEnabledFromInventory(cognitiveProperties))
                return true;
        }

        return false;
    }
}
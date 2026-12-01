using System.Text.Json;

using ArchLucid.Core.InfraEvidence;

namespace ArchLucid.Core.AzureExtractor;

/// <summary>
///     Reads workspace assignment rows from Fabric capacity list-workspaces payloads (NR-40).
/// </summary>
public static class AzureInventoryFabricCapacityWorkspaceParser
{
    public static bool TryReadWorkspaceAssignment(
        JsonElement workspaceElement,
        out string? workspaceResourceId,
        out string? workspaceDisplayName)
    {
        workspaceResourceId = null;
        workspaceDisplayName = null;

        if (workspaceElement.ValueKind is not JsonValueKind.Object)
        {
            return false;
        }

        workspaceDisplayName = TryReadNonblankString(workspaceElement, "name")
                               ?? TryReadNonblankString(workspaceElement, "displayName");

        string? id = TryReadNonblankString(workspaceElement, "id");

        if (!string.IsNullOrWhiteSpace(id)
            && id.StartsWith("/subscriptions/", StringComparison.OrdinalIgnoreCase))
        {
            workspaceResourceId = ArmResourceIdNormalizer.Normalize(id);

            return true;
        }

        if (!string.IsNullOrWhiteSpace(id))
        {
            workspaceDisplayName ??= id;
        }

        return false;
    }

    private static string? TryReadNonblankString(JsonElement element, string propertyName)
    {
        if (!element.TryGetProperty(propertyName, out JsonElement value))
        {
            return null;
        }

        string? text = value.ValueKind is JsonValueKind.String ? value.GetString()?.Trim() : null;

        return string.IsNullOrEmpty(text) ? null : text;
    }
}

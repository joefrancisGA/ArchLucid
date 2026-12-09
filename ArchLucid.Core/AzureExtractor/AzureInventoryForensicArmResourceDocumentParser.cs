using System.Text.Json;

namespace ArchLucid.Core.AzureExtractor;

public static class AzureInventoryForensicArmResourceDocumentParser
{
    public static bool TryParse(JsonElement element, out AzureInventoryForensicArmResourceDocumentRow? row)
    {
        row = null;

        if (element.ValueKind is not JsonValueKind.Object)
        {
            return false;
        }

        string? resourceId = TryReadString(element, "resourceId");

        if (string.IsNullOrWhiteSpace(resourceId))
        {
            return false;
        }

        row = new AzureInventoryForensicArmResourceDocumentRow
        {
            ResourceId = resourceId.Trim(),
            ResourceType = TryReadString(element, "resourceType")?.Trim() ?? string.Empty,
            CaptureSource = TryReadString(element, "captureSource")?.Trim() ?? string.Empty,
            Status = TryReadString(element, "status")?.Trim() ?? string.Empty,
            ApiVersion = TryReadString(element, "apiVersion"),
            DocumentJson = TryReadString(element, "document"),
            PackageSpillEntry = TryReadString(element, "packageSpillEntry"),
            ArtifactBlobUri = TryReadString(element, "artifactBlobUri"),
            WarningCode = TryReadString(element, "warningCode"),
        };

        return true;
    }

    private static string? TryReadString(JsonElement element, string propertyName)
    {
        if (!element.TryGetProperty(propertyName, out JsonElement value))
        {
            return null;
        }

        if (value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
        {
            return null;
        }

        if (value.ValueKind is not JsonValueKind.String)
        {
            return null;
        }

        return value.GetString();
    }
}
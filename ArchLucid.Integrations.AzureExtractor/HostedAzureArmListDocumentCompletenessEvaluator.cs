using System.Text.Json;

namespace ArchLucid.Integrations.AzureExtractor;

/// <summary>
///     Decides whether subscription-list ARM JSON needs a type-scoped Reader GET (inventory FND-187).
/// </summary>
internal static class HostedAzureArmListDocumentCompletenessEvaluator
{
    public static bool NeedsReaderGet(string? listDocumentJson)
    {
        if (string.IsNullOrWhiteSpace(listDocumentJson))
        {
            return true;
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(listDocumentJson);

            return PropertiesPayloadIsThin(document.RootElement);
        }
        catch (JsonException)
        {
            return true;
        }
    }

    private static bool PropertiesPayloadIsThin(JsonElement resourceElement)
    {
        if (!resourceElement.TryGetProperty("properties", out JsonElement propertiesElement))
        {
            return true;
        }

        if (propertiesElement.ValueKind is not JsonValueKind.Object)
        {
            return true;
        }

        foreach (JsonProperty property in propertiesElement.EnumerateObject())
        {
            if (!IsStatusOnlyPropertyName(property.Name))
            {
                return false;
            }
        }

        return true;
    }

    private static bool IsStatusOnlyPropertyName(string propertyName) =>
      propertyName.Equals("provisioningState", StringComparison.OrdinalIgnoreCase)
      || propertyName.Equals("state", StringComparison.OrdinalIgnoreCase)
      || propertyName.Equals("status", StringComparison.OrdinalIgnoreCase)
      || propertyName.Equals("resourceState", StringComparison.OrdinalIgnoreCase);
}
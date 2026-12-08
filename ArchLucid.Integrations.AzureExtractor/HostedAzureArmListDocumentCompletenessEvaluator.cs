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

        bool hasNonProvisioningProperty = false;

        foreach (JsonProperty property in propertiesElement.EnumerateObject())
        {
            if (property.Name.Equals("provisioningState", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            hasNonProvisioningProperty = true;

            break;
        }

        return !hasNonProvisioningProperty;
    }
}
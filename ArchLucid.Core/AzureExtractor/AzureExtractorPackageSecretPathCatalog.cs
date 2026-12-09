using System.Text;
using System.Text.Json;

namespace ArchLucid.Core.AzureExtractor;

/// <summary>
///     Replaces classified credential values before an extractor package is written (FND-186).
///     Keys stay so the JSON shape remains. The value is the placeholder, never the secret and never a hash.
/// </summary>
public static class AzureExtractorPackageSecretPathCatalog
{
    public const string Placeholder = "[REDACTED_NOT_IN_PACKAGE]";

    public static string RedactArmResourceDocument(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return json;
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(json);
            using MemoryStream buffer = new();
            using (Utf8JsonWriter writer = new(buffer))
            {
                List<string> ancestors = [];
                WriteElement(writer, document.RootElement, ancestors);
            }

            return Encoding.UTF8.GetString(buffer.ToArray());
        }
        catch (JsonException)
        {
            return Placeholder;
        }
    }

    public static IReadOnlyDictionary<string, object?> RedactProperties(IReadOnlyDictionary<string, object?>? properties)
    {
        Dictionary<string, object?> redacted = new(StringComparer.Ordinal);

        if (properties is null)
        {
            return redacted;
        }

        foreach (KeyValuePair<string, object?> entry in properties)
        {
            redacted[entry.Key] = RedactDictionaryValue(entry.Key, entry.Value);
        }

        return redacted;
    }

    private static object? RedactDictionaryValue(string key, object? value)
    {
        if (value is not string text)
        {
            return value;
        }

        string leaf = LeafName(key);

        // A JSON object stored under a credential key is walked so sibling fields stay.
        // A parse failure still drops the original value.
        if (IsPackageCredentialKey(leaf) && !LooksLikeJson(text))
        {
            return Placeholder;
        }

        if (!LooksLikeJson(text))
        {
            return text;
        }

        string? redactedJson = TryRedactJson(text, key);

        if (redactedJson is not null)
        {
            return redactedJson;
        }

        if (IsPackageCredentialKey(leaf))
        {
            return Placeholder;
        }

        return text;
    }

    private static string? TryRedactJson(string json, string propertyKey)
    {
        try
        {
            using JsonDocument document = JsonDocument.Parse(json);
            using MemoryStream buffer = new();
            using (Utf8JsonWriter writer = new(buffer))
            {
                // The dictionary key is not inside the JSON document. App settings and
                // $connections live under that key, so it has to seed the ancestor list.
                List<string> ancestors = SeedAncestors(propertyKey);
                WriteElement(writer, document.RootElement, ancestors);
            }

            return Encoding.UTF8.GetString(buffer.ToArray());
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static void WriteElement(Utf8JsonWriter writer, JsonElement element, List<string> ancestors)
    {
        if (element.ValueKind is JsonValueKind.Object)
        {
            WriteObject(writer, element, ancestors);
            return;
        }

        if (element.ValueKind is JsonValueKind.Array)
        {
            writer.WriteStartArray();

            foreach (JsonElement item in element.EnumerateArray())
            {
                WriteElement(writer, item, ancestors);
            }

            writer.WriteEndArray();
            return;
        }

        element.WriteTo(writer);
    }

    private static void WriteObject(Utf8JsonWriter writer, JsonElement element, List<string> ancestors)
    {
        writer.WriteStartObject();

        foreach (JsonProperty property in element.EnumerateObject())
        {
            writer.WritePropertyName(property.Name);

            if (IsScalar(property.Value) && ShouldRedactScalar(property.Name, property.Value, element, ancestors))
            {
                writer.WriteStringValue(Placeholder);
                continue;
            }

            if (property.Value.ValueKind is JsonValueKind.Object or JsonValueKind.Array)
            {
                ancestors.Add(property.Name);
                WriteElement(writer, property.Value, ancestors);
                ancestors.RemoveAt(ancestors.Count - 1);
                continue;
            }

            property.Value.WriteTo(writer);
        }

        writer.WriteEndObject();
    }

    private static bool ShouldRedactScalar(
        string propertyName,
        JsonElement value,
        JsonElement parent,
        List<string> ancestors)
    {
        if (IsPackageCredentialKey(propertyName))
        {
            return true;
        }

        if (!propertyName.Equals("value", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        string text = value.ValueKind is JsonValueKind.String ? value.GetString() ?? string.Empty : value.GetRawText();

        if (IsKeyVaultReference(text))
        {
            return false;
        }

        if (HasAncestor(ancestors, "appSettings"))
        {
            string? settingName = ReadSiblingString(parent, "name");

            return IsAppSettingSecretName(settingName)
                || AzureInventoryAppSettingHostRedactor.ContainsSecretMarker(text);
        }

        if (HasAncestor(ancestors, "parameterValues") || HasAncestor(ancestors, "parameterValueSet"))
        {
            return true;
        }

        return false;
    }

    /// <summary>
    ///     Package credential names include connection-string keys the shared classifier skips.
    ///     <see cref="AzureExtractorSensitivePropertyRedactor.IsSensitiveKey" /> treats a letter
    ///     before <c>connectionstring</c> as an embedded word, so <c>primaryConnectionString</c> would stay.
    /// </summary>
    private static bool IsPackageCredentialKey(string? propertyKey)
    {
        if (AzureExtractorSensitivePropertyRedactor.IsSensitiveKey(propertyKey))
        {
            return true;
        }

        return ContainsCredentialFragment(propertyKey, "connectionstring");
    }

    private static bool IsAppSettingSecretName(string? settingName)
    {
        if (IsPackageCredentialKey(settingName))
        {
            return true;
        }

        return ContainsCredentialFragment(settingName, "password")
            || ContainsCredentialFragment(settingName, "secret")
            || ContainsCredentialFragment(settingName, "accesskey")
            || ContainsCredentialFragment(settingName, "accountkey")
            || ContainsCredentialFragment(settingName, "apikey")
            || ContainsCredentialFragment(settingName, "privatekey")
            || ContainsCredentialFragment(settingName, "clientsecret");
    }

    private static bool ContainsCredentialFragment(string? propertyKey, string fragment)
    {
        if (string.IsNullOrWhiteSpace(propertyKey))
        {
            return false;
        }

        string normalized = propertyKey.Replace("-", string.Empty, StringComparison.Ordinal)
            .Replace("_", string.Empty, StringComparison.Ordinal)
            .ToLowerInvariant();
        int index = 0;

        while (index < normalized.Length)
        {
            index = normalized.IndexOf(fragment, index, StringComparison.Ordinal);

            if (index < 0)
            {
                return false;
            }

            if (!IsNegatedCredentialFragment(normalized, index, fragment))
            {
                return true;
            }

            index++;
        }

        return false;
    }

    private static bool IsNegatedCredentialFragment(string normalized, int fragmentIndex, string fragment)
    {
        ReadOnlySpan<char> before = normalized.AsSpan(0, fragmentIndex);

        if (before.EndsWith("non", StringComparison.Ordinal)
            || before.EndsWith("no", StringComparison.Ordinal)
            || before.EndsWith("un", StringComparison.Ordinal))
        {
            return true;
        }

        if (fragmentIndex + fragment.Length >= normalized.Length)
        {
            return false;
        }

        ReadOnlySpan<char> after = normalized.AsSpan(fragmentIndex + fragment.Length);

        return after.StartsWith("less", StringComparison.Ordinal)
            || after.StartsWith("free", StringComparison.Ordinal)
            || after.StartsWith("izer", StringComparison.Ordinal);
    }

    private static List<string> SeedAncestors(string propertyKey)
    {
        List<string> ancestors = [];
        string[] segments = propertyKey.Split('.', StringSplitOptions.RemoveEmptyEntries);

        foreach (string segment in segments)
        {
            ancestors.Add(segment);
        }

        return ancestors;
    }

    private static bool IsScalar(JsonElement value)
    {
        return value.ValueKind is JsonValueKind.String
            or JsonValueKind.Number
            or JsonValueKind.True
            or JsonValueKind.False
            or JsonValueKind.Null;
    }

    private static bool HasAncestor(List<string> ancestors, string name)
    {
        foreach (string ancestor in ancestors)
        {
            if (ancestor.Equals(name, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private static string? ReadSiblingString(JsonElement parent, string propertyName)
    {
        if (!parent.TryGetProperty(propertyName, out JsonElement sibling)
            || sibling.ValueKind is not JsonValueKind.String)
        {
            return null;
        }

        return sibling.GetString();
    }

    private static bool IsKeyVaultReference(string text)
    {
        return text.Contains("@Microsoft.KeyVault", StringComparison.OrdinalIgnoreCase)
            || text.Contains(".vault.azure.net", StringComparison.OrdinalIgnoreCase);
    }

    private static bool LooksLikeJson(string text)
    {
        string trimmed = text.TrimStart();

        return trimmed.StartsWith('{') || trimmed.StartsWith('[');
    }

    private static string LeafName(string key)
    {
        int separator = key.LastIndexOf('.');

        if (separator < 0 || separator == key.Length - 1)
        {
            return key;
        }

        return key[(separator + 1)..];
    }
}

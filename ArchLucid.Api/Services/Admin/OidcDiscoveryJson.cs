using System.Text.Json;

namespace ArchLucid.Api.Services.Admin;

/// <summary>Reads the shared JSON shape expected by the OIDC diagnostics consumers.</summary>
internal static class OidcDiscoveryJson
{
    internal static JsonElement RequireConfigurationObject(JsonDocument document)
    {
        JsonElement root = document.RootElement;

        if (root.ValueKind != JsonValueKind.Object)
            throw new JsonException("OpenID configuration must be a JSON object.");

        return root;
    }

    internal static string? ReadOptionalString(JsonElement root, string propertyName)
    {
        if (!root.TryGetProperty(propertyName, out JsonElement property) || property.ValueKind == JsonValueKind.Null)
            return null;

        if (property.ValueKind != JsonValueKind.String)
            throw new JsonException($"OpenID configuration field '{propertyName}' must be a string.");

        string? value = property.GetString();

        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}

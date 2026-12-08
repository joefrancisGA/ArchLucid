using System.Text.Json;

namespace ArchLucid.Core.AzureExtractor;

/// <summary>
///     Checked-in promised snapshot property keys per ARM type (inventory FND-189).
/// </summary>
public sealed class AzureInventoryFlattenedKeyManifest
{
    public required int SchemaVersion { get; init; }

    public required string Family { get; init; }

    public required IReadOnlyList<AzureInventoryFlattenedKeyManifestEntry> Entries { get; init; }

    public static AzureInventoryFlattenedKeyManifest Parse(string json)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(json);

        using JsonDocument document = JsonDocument.Parse(json);
        JsonElement root = document.RootElement;

        int schemaVersion = root.TryGetProperty("schemaVersion", out JsonElement versionElement)
                            && versionElement.TryGetInt32(out int parsedVersion)
            ? parsedVersion
            : 0;

        string family = root.TryGetProperty("family", out JsonElement familyElement)
                        && familyElement.ValueKind == JsonValueKind.String
            ? familyElement.GetString() ?? string.Empty
            : string.Empty;

        List<AzureInventoryFlattenedKeyManifestEntry> entries = [];

        if (root.TryGetProperty("entries", out JsonElement entriesElement)
            && entriesElement.ValueKind == JsonValueKind.Array)
        {
            foreach (JsonElement entryElement in entriesElement.EnumerateArray())
            {
                string? resourceType = entryElement.TryGetProperty("resourceType", out JsonElement typeElement)
                                       && typeElement.ValueKind == JsonValueKind.String
                    ? typeElement.GetString()
                    : null;

                if (string.IsNullOrWhiteSpace(resourceType))
                {
                    continue;
                }

                List<string> promisedKeys = [];

                if (entryElement.TryGetProperty("promisedKeys", out JsonElement keysElement)
                    && keysElement.ValueKind == JsonValueKind.Array)
                {
                    foreach (JsonElement keyElement in keysElement.EnumerateArray())
                    {
                        if (keyElement.ValueKind == JsonValueKind.String)
                        {
                            string? key = keyElement.GetString();

                            if (!string.IsNullOrWhiteSpace(key))
                            {
                                promisedKeys.Add(key.Trim());
                            }
                        }
                    }
                }

                entries.Add(new AzureInventoryFlattenedKeyManifestEntry
                {
                    ResourceType = resourceType,
                    PromisedKeys = promisedKeys,
                });
            }
        }

        return new AzureInventoryFlattenedKeyManifest
        {
            SchemaVersion = schemaVersion,
            Family = family,
            Entries = entries,
        };
    }

    public static IReadOnlyList<string> FindMissingPromisedKeys(
        AzureInventoryFlattenedKeyManifestEntry entry,
        IReadOnlyDictionary<string, string> flattenedProperties)
    {
        ArgumentNullException.ThrowIfNull(entry);
        ArgumentNullException.ThrowIfNull(flattenedProperties);

        List<string> missing = [];

        foreach (string promisedKey in entry.PromisedKeys)
        {
            if (string.IsNullOrWhiteSpace(promisedKey))
            {
                continue;
            }

            if (!flattenedProperties.ContainsKey(promisedKey))
            {
                missing.Add(promisedKey);
            }
        }

        return missing;
    }
}
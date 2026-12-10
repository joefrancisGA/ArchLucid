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

        if (!root.TryGetProperty("schemaVersion", out JsonElement versionElement)
            || !AzureInventoryArmTolerantScalarReader.TryReadInt32(versionElement, out int schemaVersion))
        {
            throw new JsonException("Manifest is missing required integer property 'schemaVersion'.");
        }

        // FND-189 strict manifest CI: only known schema versions should be accepted.

        if (schemaVersion != 1)
        {
            throw new JsonException($"Unsupported manifest 'schemaVersion' ({schemaVersion}). Expected 1.");
        }

        if (!root.TryGetProperty("family", out JsonElement familyElement)
            || familyElement.ValueKind != JsonValueKind.String)
        {
            throw new JsonException("Manifest is missing required string property 'family'.");
        }

        string family = (familyElement.GetString() ?? string.Empty).Trim();

        if (string.IsNullOrWhiteSpace(family))
        {
            throw new JsonException("Manifest property 'family' must be a non-empty string.");
        }

        if (!root.TryGetProperty("entries", out JsonElement entriesElement)
            || entriesElement.ValueKind != JsonValueKind.Array)
        {
            throw new JsonException("Manifest is missing required array property 'entries'.");
        }

        if (entriesElement.GetArrayLength() == 0)
        {
            throw new JsonException("Manifest property 'entries' must not be empty.");
        }

        List<AzureInventoryFlattenedKeyManifestEntry> entries = [];

        int entryIndex = 0;

        foreach (JsonElement entryElement in entriesElement.EnumerateArray())
        {
            string? resourceType = entryElement.TryGetProperty("resourceType", out JsonElement typeElement)
                                   && typeElement.ValueKind == JsonValueKind.String
                ? typeElement.GetString()
                : null;

            resourceType = resourceType?.Trim();

            if (string.IsNullOrWhiteSpace(resourceType))
            {
                throw new JsonException($"Manifest entry at index {entryIndex} is missing required non-empty string property 'resourceType'.");
            }

            List<string> promisedKeys = [];

            if (!entryElement.TryGetProperty("promisedKeys", out JsonElement keysElement))
            {
                throw new JsonException($"Manifest entry '{resourceType}' (index {entryIndex}) is missing required array property 'promisedKeys'.");
            }

            if (keysElement.ValueKind != JsonValueKind.Array)
            {
                throw new JsonException($"Manifest entry '{resourceType}' (index {entryIndex}) property 'promisedKeys' must be an array.");
            }

            foreach (JsonElement keyElement in keysElement.EnumerateArray())
            {
                if (keyElement.ValueKind != JsonValueKind.String)
                {
                    continue;
                }

                string? key = keyElement.GetString();

                if (!string.IsNullOrWhiteSpace(key))
                {
                    promisedKeys.Add(key.Trim());
                }
            }

            entries.Add(new AzureInventoryFlattenedKeyManifestEntry
            {
                ResourceType = resourceType,
                PromisedKeys = promisedKeys,
            });

            entryIndex++;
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
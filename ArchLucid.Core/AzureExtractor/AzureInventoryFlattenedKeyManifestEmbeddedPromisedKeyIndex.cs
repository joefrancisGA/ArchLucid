using System.Reflection;
using System.Text.Json;

namespace ArchLucid.Core.AzureExtractor;

/// <summary>
///     Embedded strict-manifest promised keys for inventory FND-189 materialize choke-point (auto-flatten path).
/// </summary>
public static class AzureInventoryFlattenedKeyManifestEmbeddedPromisedKeyIndex
{
    private const string EmbeddedResourceName =
        "ArchLucid.Core.AzureExtractor.InventoryFloor.fnd189-promised-key-index.json";

    private static readonly Lazy<IReadOnlyDictionary<string, HashSet<string>>> LazyIndex = new(LoadIndex);

    public static IReadOnlyDictionary<string, HashSet<string>> PromisedKeysByResourceType => LazyIndex.Value;

    public static bool IsStrictManifestResourceType(string resourceType)
    {
        if (string.IsNullOrWhiteSpace(resourceType))
        {
            return false;
        }

        return PromisedKeysByResourceType.ContainsKey(resourceType.Trim());
    }

    public static bool IsPromisedFlattenedKey(string resourceType, string propertyKey)
    {
        if (!IsStrictManifestResourceType(resourceType))
        {
            return true;
        }

        return AzureInventoryFlattenedKeyManifestCatalog.IsPromisedKey(
            resourceType,
            propertyKey,
            PromisedKeysByResourceType);
    }

    private static IReadOnlyDictionary<string, HashSet<string>> LoadIndex()
    {
        Assembly assembly = typeof(AzureInventoryFlattenedKeyManifestEmbeddedPromisedKeyIndex).Assembly;

        using Stream? stream = assembly.GetManifestResourceStream(EmbeddedResourceName);

        if (stream is null)
        {
            throw new InvalidOperationException(
                $"Embedded FND-189 promised-key index resource '{EmbeddedResourceName}' was not found.");
        }

        using StreamReader reader = new(stream);
        string json = reader.ReadToEnd();

        using JsonDocument document = JsonDocument.Parse(json);
        JsonElement root = document.RootElement;

        if (!root.TryGetProperty("schemaVersion", out JsonElement versionElement)
            || !AzureInventoryArmTolerantScalarReader.TryReadInt32(versionElement, out int schemaVersion)
            || schemaVersion != 1)
        {
            throw new JsonException("Embedded promised-key index requires schemaVersion 1.");
        }

        if (!root.TryGetProperty("index", out JsonElement indexElement)
            || indexElement.ValueKind != JsonValueKind.Object)
        {
            throw new JsonException("Embedded promised-key index is missing object property 'index'.");
        }

        Dictionary<string, HashSet<string>> index = new(StringComparer.OrdinalIgnoreCase);

        foreach (JsonProperty typeProperty in indexElement.EnumerateObject())
        {
            if (typeProperty.Value.ValueKind != JsonValueKind.Array)
            {
                continue;
            }

            HashSet<string> keys = new(StringComparer.OrdinalIgnoreCase);

            foreach (JsonElement keyElement in typeProperty.Value.EnumerateArray())
            {
                if (keyElement.ValueKind != JsonValueKind.String)
                {
                    continue;
                }

                string? key = keyElement.GetString();

                if (!string.IsNullOrWhiteSpace(key))
                {
                    keys.Add(key.Trim());
                }
            }

            if (keys.Count > 0)
            {
                index[typeProperty.Name] = keys;
            }
        }

        return index;
    }
}
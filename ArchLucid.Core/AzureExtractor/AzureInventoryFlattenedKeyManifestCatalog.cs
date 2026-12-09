namespace ArchLucid.Core.AzureExtractor;

/// <summary>
///     Union of promised flattened keys across inventory-floor manifest families (FND-189).
/// </summary>
public static class AzureInventoryFlattenedKeyManifestCatalog
{
    public static IReadOnlyDictionary<string, HashSet<string>> BuildPromisedKeyIndex(
        IEnumerable<AzureInventoryFlattenedKeyManifest> manifests)
    {
        ArgumentNullException.ThrowIfNull(manifests);

        Dictionary<string, HashSet<string>> index = new(StringComparer.OrdinalIgnoreCase);

        foreach (AzureInventoryFlattenedKeyManifest manifest in manifests)
        {
            foreach (AzureInventoryFlattenedKeyManifestEntry entry in manifest.Entries)
            {
                if (!index.TryGetValue(entry.ResourceType, out HashSet<string>? keys))
                {
                    keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    index[entry.ResourceType] = keys;
                }

                foreach (string promisedKey in entry.PromisedKeys)
                {
                    if (!string.IsNullOrWhiteSpace(promisedKey))
                    {
                        keys.Add(promisedKey.Trim());
                    }
                }
            }
        }

        return index;
    }

    public static bool IsPromisedKey(
        string resourceType,
        string propertyKey,
        IReadOnlyDictionary<string, HashSet<string>> promisedKeyIndex)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(resourceType);
        ArgumentException.ThrowIfNullOrWhiteSpace(propertyKey);
        ArgumentNullException.ThrowIfNull(promisedKeyIndex);

        if (!promisedKeyIndex.TryGetValue(resourceType.Trim(), out HashSet<string>? keys))
        {
            return false;
        }

        if (keys.Contains(propertyKey))
        {
            return true;
        }

        return AzureInventoryFlattenedKeyManifestIndexedKey.TryMatchIndexedFamily(propertyKey, keys);
    }
}
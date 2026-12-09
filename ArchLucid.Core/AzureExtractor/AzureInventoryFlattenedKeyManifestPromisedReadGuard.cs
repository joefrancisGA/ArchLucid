namespace ArchLucid.Core.AzureExtractor;

/// <summary>
///     FND-189 guard: for ARM types present in the strict fixture manifest set, flattened reads must be promised.
/// </summary>
public static class AzureInventoryFlattenedKeyManifestPromisedReadGuard
{
    public static void EnsureReadAllowedForManifestedResourceType(
        string resourceType,
        string propertyKey,
        IReadOnlyDictionary<string, HashSet<string>> promisedKeyIndex)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(resourceType);
        ArgumentException.ThrowIfNullOrWhiteSpace(propertyKey);
        ArgumentNullException.ThrowIfNull(promisedKeyIndex);

        var resourceTypeTrimmed = resourceType.Trim();
        var propertyKeyTrimmed = propertyKey.Trim();

        if (!promisedKeyIndex.ContainsKey(resourceTypeTrimmed))
        {
            return;
        }

        if (AzureInventoryFlattenedKeyManifestCatalog.IsPromisedKey(resourceTypeTrimmed, propertyKeyTrimmed, promisedKeyIndex))
        {
            return;
        }

        throw new InvalidOperationException(
            $"FND-189 unmanifested flattened read for type '{resourceTypeTrimmed}': '{propertyKeyTrimmed}'.");
    }
}
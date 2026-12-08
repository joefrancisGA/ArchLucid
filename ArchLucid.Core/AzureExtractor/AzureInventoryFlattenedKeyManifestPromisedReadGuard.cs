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

        if (!promisedKeyIndex.ContainsKey(resourceType.Trim()))
        {
            return;
        }

        if (AzureInventoryFlattenedKeyManifestCatalog.IsPromisedKey(resourceType, propertyKey, promisedKeyIndex))
        {
            return;
        }

        throw new InvalidOperationException(
            $"FND-189 unmanifested flattened read for type '{resourceType.Trim()}': '{propertyKey.Trim()}'.");
    }
}
namespace ArchLucid.Core.AzureExtractor;

/// <summary>Reads flattened inventory values stored with optional <c>[index]</c> suffixes.</summary>
public static class AzureInventoryIndexedPropertyValueReader
{
    public static IEnumerable<string> ReadValues(
        IReadOnlyDictionary<string, string> properties,
        string propertyKeyPrefix)
    {
        ArgumentNullException.ThrowIfNull(properties);
        ArgumentException.ThrowIfNullOrWhiteSpace(propertyKeyPrefix);

        bool hasIndexedKeys = properties.Keys.Any(
            key => key.StartsWith($"{propertyKeyPrefix}[", StringComparison.OrdinalIgnoreCase));

        foreach (KeyValuePair<string, string> entry in properties)
        {
            if (string.IsNullOrWhiteSpace(entry.Value))
            {
                continue;
            }

            if (entry.Key.Equals(propertyKeyPrefix, StringComparison.OrdinalIgnoreCase))
            {
                if (hasIndexedKeys)
                {
                    continue;
                }

                yield return entry.Value.Trim();

                continue;
            }

            if (!entry.Key.StartsWith($"{propertyKeyPrefix}[", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            yield return entry.Value.Trim();
        }
    }
}
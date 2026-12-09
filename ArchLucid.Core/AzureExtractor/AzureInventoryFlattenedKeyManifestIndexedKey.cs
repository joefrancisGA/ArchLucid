namespace ArchLucid.Core.AzureExtractor;

/// <summary>
///     Matches flattened keys like <c>privateLinkServiceId[0]</c> to manifest entries that list indexed families.
/// </summary>
internal static class AzureInventoryFlattenedKeyManifestIndexedKey
{
    public static bool TryMatchIndexedFamily(string propertyKey, HashSet<string> promisedKeys)
    {
        int bracket = propertyKey.IndexOf('[', StringComparison.Ordinal);

        if (bracket <= 0 || !propertyKey.EndsWith(']'))
        {
            return false;
        }

        string prefix = propertyKey[..bracket];
        ReadOnlySpan<char> indexSpan = propertyKey.AsSpan(bracket + 1, propertyKey.Length - bracket - 2);

        if (indexSpan.IsEmpty || !indexSpan.ContainsOnlyDigits())
        {
            return false;
        }

        if (promisedKeys.Contains(propertyKey))
        {
            return true;
        }

        return promisedKeys.Contains(prefix);
    }

    private static bool ContainsOnlyDigits(this ReadOnlySpan<char> value)
    {
        foreach (char character in value)
        {
            if (character is < '0' or > '9')
            {
                return false;
            }
        }

        return true;
    }
}
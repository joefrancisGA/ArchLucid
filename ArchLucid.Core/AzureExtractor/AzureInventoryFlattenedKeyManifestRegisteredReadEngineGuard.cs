namespace ArchLucid.Core.AzureExtractor;

/// <summary>
///     Executable FND-189 checks: registry integrity and consumer source literals.
/// </summary>
public static class AzureInventoryFlattenedKeyManifestRegisteredReadEngineGuard
{
    public static IReadOnlyList<string> FindDuplicateTriples(
        IReadOnlyList<AzureInventoryFlattenedKeyManifestRegisteredRead> reads)
    {
        ArgumentNullException.ThrowIfNull(reads);

        HashSet<string> seen = new(StringComparer.OrdinalIgnoreCase);
        List<string> duplicates = [];

        foreach (AzureInventoryFlattenedKeyManifestRegisteredRead read in reads)
        {
            string triple =
                $"{read.Consumer}::{read.ResourceType}::{read.PropertyKey}";

            if (!seen.Add(triple))
            {
                duplicates.Add(triple);
            }
        }

        return duplicates;
    }

    public static IReadOnlyList<string> FindConsumersMissingFromOracle(
        IReadOnlyList<AzureInventoryFlattenedKeyManifestRegisteredRead> reads,
        AzureInventoryFlattenedKeyManifestEngineReadGuardOracle oracle)
    {
        ArgumentNullException.ThrowIfNull(reads);
        ArgumentNullException.ThrowIfNull(oracle);

        HashSet<string> missing = new(StringComparer.Ordinal);

        foreach (AzureInventoryFlattenedKeyManifestRegisteredRead read in reads)
        {
            if (!oracle.Consumers.ContainsKey(read.Consumer))
            {
                missing.Add(read.Consumer);
            }
        }

        return missing.OrderBy(name => name, StringComparer.Ordinal).ToList();
    }

    public static IReadOnlyList<string> FindReadsWhosePropertyKeysAreAbsentFromConsumerSource(
        IReadOnlyList<AzureInventoryFlattenedKeyManifestRegisteredRead> reads,
        AzureInventoryFlattenedKeyManifestEngineReadGuardOracle oracle,
        Func<string, string> readSourceText)
    {
        ArgumentNullException.ThrowIfNull(reads);
        ArgumentNullException.ThrowIfNull(oracle);
        ArgumentNullException.ThrowIfNull(readSourceText);

        Dictionary<string, string> sourceTextByConsumer = new(StringComparer.Ordinal);
        List<string> violations = [];

        foreach (AzureInventoryFlattenedKeyManifestRegisteredRead read in reads)
        {
            if (!oracle.Consumers.TryGetValue(read.Consumer, out AzureInventoryFlattenedKeyManifestEngineReadGuardOracle.EngineReadGuardConsumerEntry? entry))
            {
                continue;
            }

            if (!sourceTextByConsumer.TryGetValue(read.Consumer, out string? combinedSource))
            {
                List<string> chunks = [];

                foreach (string relativePath in entry.SourceRelativePaths)
                {
                    chunks.Add(readSourceText(relativePath));
                }

                combinedSource = string.Join('\n', chunks);
                sourceTextByConsumer[read.Consumer] = combinedSource;
            }

            string literalToken = SourceLiteralTokenForRegistryPropertyKey(read.PropertyKey);

            if (combinedSource.Contains(literalToken, StringComparison.Ordinal))
            {
                continue;
            }

            violations.Add($"{read.Consumer}::{read.ResourceType}::{read.PropertyKey}");
        }

        return violations;
    }

    public static string SourceLiteralTokenForRegistryPropertyKey(string propertyKey)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(propertyKey);

        int bracketIndex = propertyKey.IndexOf('[');

        if (bracketIndex > 0)
        {
            return propertyKey[..bracketIndex];
        }

        return propertyKey.Trim();
    }
}
using System.Text.Json;

namespace ArchLucid.Core.AzureExtractor;

/// <summary>
///     Snapshot engines that read flattened inventory property keys (inventory FND-189 registry).
/// </summary>
public sealed class AzureInventoryFlattenedKeyManifestRegisteredRead
{
    public required string Consumer { get; init; }

    public required string ResourceType { get; init; }

    public required string PropertyKey { get; init; }

    public static IReadOnlyList<AzureInventoryFlattenedKeyManifestRegisteredRead> ParseRegistry(string json)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(json);

        using JsonDocument document = JsonDocument.Parse(json);
        JsonElement root = document.RootElement;

        if (!root.TryGetProperty("schemaVersion", out JsonElement versionElement)
            || !AzureInventoryArmTolerantScalarReader.TryReadInt32(versionElement, out int schemaVersion)
            || schemaVersion != 1)
        {
            throw new JsonException("Registered-read registry requires schemaVersion 1.");
        }

        if (!root.TryGetProperty("reads", out JsonElement readsElement)
            || readsElement.ValueKind != JsonValueKind.Array)
        {
            throw new JsonException("Registered-read registry is missing array property 'reads'.");
        }

        List<AzureInventoryFlattenedKeyManifestRegisteredRead> reads = [];

        foreach (JsonElement readElement in readsElement.EnumerateArray())
        {
            string? consumer = ReadString(readElement, "consumer");
            string? resourceType = ReadString(readElement, "resourceType");
            string? propertyKey = ReadString(readElement, "propertyKey");

            if (string.IsNullOrWhiteSpace(consumer)
                || string.IsNullOrWhiteSpace(resourceType)
                || string.IsNullOrWhiteSpace(propertyKey))
            {
                continue;
            }

            reads.Add(new AzureInventoryFlattenedKeyManifestRegisteredRead
            {
                Consumer = consumer.Trim(),
                ResourceType = resourceType.Trim(),
                PropertyKey = propertyKey.Trim(),
            });
        }

        return reads;
    }

    public static IReadOnlyList<string> FindReadsMissingFromManifest(
        IReadOnlyList<AzureInventoryFlattenedKeyManifestRegisteredRead> reads,
        IReadOnlyDictionary<string, HashSet<string>> promisedKeyIndex)
    {
        ArgumentNullException.ThrowIfNull(reads);
        ArgumentNullException.ThrowIfNull(promisedKeyIndex);

        List<string> violations = [];

        foreach (AzureInventoryFlattenedKeyManifestRegisteredRead read in reads)
        {
            if (AzureInventoryFlattenedKeyManifestCatalog.IsPromisedKey(
                    read.ResourceType,
                    read.PropertyKey,
                    promisedKeyIndex))
            {
                continue;
            }

            violations.Add($"{read.Consumer}::{read.ResourceType}::{read.PropertyKey}");
        }

        return violations;
    }

    private static string? ReadString(JsonElement element, string propertyName)
    {
        if (!element.TryGetProperty(propertyName, out JsonElement value)
            || value.ValueKind != JsonValueKind.String)
        {
            return null;
        }

        return value.GetString();
    }
}
using System.Text.Json;

namespace ArchLucid.Core.AzureExtractor;

/// <summary>
///     Maps registered-read consumers to on-disk engine source paths (inventory FND-189 executable guard).
/// </summary>
public sealed class AzureInventoryFlattenedKeyManifestEngineReadGuardOracle
{
    public required IReadOnlyDictionary<string, EngineReadGuardConsumerEntry> Consumers { get; init; }

    public static AzureInventoryFlattenedKeyManifestEngineReadGuardOracle Parse(string json)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(json);

        using JsonDocument document = JsonDocument.Parse(json);
        JsonElement root = document.RootElement;

        if (!root.TryGetProperty("schemaVersion", out JsonElement versionElement)
            || !AzureInventoryArmTolerantScalarReader.TryReadInt32(versionElement, out int schemaVersion)
            || schemaVersion != 1)
        {
            throw new JsonException("Engine read-guard oracle requires schemaVersion 1.");
        }

        if (!root.TryGetProperty("consumers", out JsonElement consumersElement)
            || consumersElement.ValueKind != JsonValueKind.Object)
        {
            throw new JsonException("Engine read-guard oracle is missing object property 'consumers'.");
        }

        Dictionary<string, EngineReadGuardConsumerEntry> consumers =
            new(StringComparer.Ordinal);

        foreach (JsonProperty consumerProperty in consumersElement.EnumerateObject())
        {
            JsonElement entryElement = consumerProperty.Value;

            if (!entryElement.TryGetProperty("sourceRelativePaths", out JsonElement pathsElement)
                || pathsElement.ValueKind != JsonValueKind.Array)
            {
                throw new JsonException(
                    $"Consumer '{consumerProperty.Name}' is missing array 'sourceRelativePaths'.");
            }

            List<string> paths = [];

            foreach (JsonElement pathElement in pathsElement.EnumerateArray())
            {
                if (pathElement.ValueKind != JsonValueKind.String)
                {
                    throw new JsonException(
                        $"Consumer '{consumerProperty.Name}' has non-string entry in 'sourceRelativePaths' (was {pathElement.ValueKind}).");
                }

                string? path = pathElement.GetString();

                if (!string.IsNullOrWhiteSpace(path))
                {
                    paths.Add(path.Trim());
                }
            }

            if (paths.Count is 0)
            {
                throw new JsonException(
                    $"Consumer '{consumerProperty.Name}' must list at least one sourceRelativePaths entry.");
            }

            consumers[consumerProperty.Name] = new EngineReadGuardConsumerEntry
            {
                SourceRelativePaths = paths,
            };
        }

        return new AzureInventoryFlattenedKeyManifestEngineReadGuardOracle
        {
            Consumers = consumers,
        };
    }

    public sealed class EngineReadGuardConsumerEntry
    {
        public required IReadOnlyList<string> SourceRelativePaths { get; init; }
    }
}
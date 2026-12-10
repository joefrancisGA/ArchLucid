using System.Text;
using System.Text.Json;

namespace ArchLucid.Core.AzureExtractor;

/// <summary>
///     Merges generic scalar paths from hydrated forensic ARM JSON into snapshot properties (inventory FND-188).
///     Curated <c>HostedAzureInventoryResourcePropertyExpander</c> keys win on conflict until FND-189 manifest parity.
/// </summary>
public static class AzureInventoryForensicArmPropertyAutoFlattener
{
    public sealed class MergeResult
    {
        public required int AddedKeyCount { get; init; }

        public required int SkippedUnmanifestedKeyCount { get; init; }

        public required bool PayloadCapped { get; init; }
    }

    public static MergeResult MergeFromForensicDocument(
        IDictionary<string, string> properties,
        string resourceType,
        string? forensicArmDocumentJson)
    {
        ArgumentNullException.ThrowIfNull(properties);
        ArgumentException.ThrowIfNullOrWhiteSpace(resourceType);

        if (string.IsNullOrWhiteSpace(forensicArmDocumentJson))
        {
            return new MergeResult
            {
                AddedKeyCount = 0,
                SkippedUnmanifestedKeyCount = 0,
                PayloadCapped = false,
            };
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(forensicArmDocumentJson);

            if (!document.RootElement.TryGetProperty("properties", out JsonElement propertiesElement)
                || propertiesElement.ValueKind is not JsonValueKind.Object)
            {
                return new MergeResult
                {
                    AddedKeyCount = 0,
                    SkippedUnmanifestedKeyCount = 0,
                    PayloadCapped = false,
                };
            }

            Dictionary<string, string> flattened = new(StringComparer.OrdinalIgnoreCase);
            WalkObject(propertiesElement, string.Empty, flattened, depth: 0);

            int addedBytes = 0;
            int addedKeys = 0;
            int skippedUnmanifestedKeys = 0;
            bool capped = false;

            foreach (KeyValuePair<string, string> entry in flattened.OrderBy(static pair => pair.Key, StringComparer.Ordinal))
            {
                if (properties.ContainsKey(entry.Key))
                {
                    continue;
                }

                if (!AzureInventoryImportedSnapshotPropertyGate.IsAllowedPropertyKey(resourceType, entry.Key))
                {
                    continue;
                }

                if (!AzureInventoryFlattenedKeyManifestEmbeddedPromisedKeyIndex.IsPromisedFlattenedKey(
                        resourceType,
                        entry.Key))
                {
                    skippedUnmanifestedKeys++;
                    continue;
                }

                int entryBytes = Encoding.UTF8.GetByteCount(entry.Key) + Encoding.UTF8.GetByteCount(entry.Value);

                if (addedBytes + entryBytes > AzureInventoryForensicArmAutoFlattenConstants.MaxAddedPayloadUtf8Bytes)
                {
                    capped = true;
                    break;
                }

                properties[entry.Key] = entry.Value;
                addedBytes += entryBytes;
                addedKeys++;
            }

            if (capped)
            {
                properties[AzureInventoryForensicArmAutoFlattenConstants.PayloadCappedKey] = bool.TrueString;
                properties[AzureInventoryForensicArmAutoFlattenConstants.OverflowEvidenceKey] =
                    AzureExtractorPackageZipEntryNames.ForensicArmResourceDocuments;
            }

            return new MergeResult
            {
                AddedKeyCount = addedKeys,
                SkippedUnmanifestedKeyCount = skippedUnmanifestedKeys,
                PayloadCapped = capped,
            };
        }
        catch (JsonException)
        {
            return new MergeResult
            {
                AddedKeyCount = 0,
                SkippedUnmanifestedKeyCount = 0,
                PayloadCapped = false,
            };
        }
    }

    private static void WalkObject(
        JsonElement element,
        string pathPrefix,
        Dictionary<string, string> flattened,
        int depth)
    {
        if (depth > AzureInventoryForensicArmAutoFlattenConstants.MaxWalkDepth)
        {
            return;
        }

        foreach (JsonProperty property in element.EnumerateObject())
        {
            string segment = property.Name;
            string path = string.IsNullOrEmpty(pathPrefix) ? segment : $"{pathPrefix}.{segment}";
            WalkElement(property.Value, path, flattened, depth + 1);
        }
    }

    private static void WalkElement(
        JsonElement element,
        string path,
        Dictionary<string, string> flattened,
        int depth)
    {
        if (depth > AzureInventoryForensicArmAutoFlattenConstants.MaxWalkDepth)
        {
            return;
        }

        if (element.ValueKind is JsonValueKind.Object)
        {
            WalkObject(element, path, flattened, depth);
            return;
        }

        if (element.ValueKind is JsonValueKind.Array)
        {
            int index = 0;

            foreach (JsonElement item in element.EnumerateArray())
            {
                string indexedPath = $"{path}.{index}";
                WalkElement(item, indexedPath, flattened, depth + 1);
                index++;
            }

            return;
        }

        if (!TryFormatScalar(element, out string? scalar))
        {
            return;
        }

        if (string.Equals(scalar, AzureExtractorPackageSecretPathCatalog.Placeholder, StringComparison.Ordinal))
        {
            flattened[path] = scalar!;
            return;
        }

        string leaf = LeafSegment(path);

        if (AzureExtractorSensitivePropertyRedactor.IsSensitiveKey(leaf))
        {
            flattened[path] = AzureExtractorSensitivePropertyRedactor.RedactValue(scalar!) ?? string.Empty;
            return;
        }

        flattened[path] = scalar!;
    }

    private static bool TryFormatScalar(JsonElement element, out string? value)
    {
        if (AzureInventoryArmTolerantScalarReader.TryReadBooleanLiteral(element, out bool booleanLiteral))
        {
            value = booleanLiteral ? bool.TrueString : bool.FalseString;

            return true;
        }

        value = element.ValueKind switch
        {
            JsonValueKind.String => TruncateScalar(element.GetString() ?? string.Empty),
            JsonValueKind.Number => element.GetRawText(),
            JsonValueKind.Null => string.Empty,
            _ => null,
        };

        return value is not null;
    }

    private static string TruncateScalar(string text)
    {
        if (Encoding.UTF8.GetByteCount(text) <= AzureInventoryForensicArmAutoFlattenConstants.MaxScalarUtf8Bytes)
        {
            return text;
        }

        int charBudget = AzureInventoryForensicArmAutoFlattenConstants.MaxScalarUtf8Bytes;

        while (charBudget > 0 && Encoding.UTF8.GetByteCount(text.AsSpan(0, charBudget)) >
               AzureInventoryForensicArmAutoFlattenConstants.MaxScalarUtf8Bytes)
        {
            charBudget--;
        }

        return text[..charBudget];
    }

    private static string LeafSegment(string path)
    {
        int lastDot = path.LastIndexOf('.');

        if (lastDot < 0)
        {
            return path;
        }

        return path[(lastDot + 1)..];
    }
}
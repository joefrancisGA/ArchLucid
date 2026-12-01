using System.Text.Json;

using ArchLucid.Core.InfraEvidence;

namespace ArchLucid.Core.AzureExtractor;

/// <summary>Reads the protected VM or VMSS ARM id from a restore point collection (NR-03).</summary>
public static class AzureInventoryRestorePointCollectionSourceParser
{
    public static string? Parse(IReadOnlyDictionary<string, string> properties)
    {
        ArgumentNullException.ThrowIfNull(properties);

        if (properties.TryGetValue(
                InventoryDiagramParentAttachmentPropertyKeys.RestorePointSourceArmId,
                out string? hydrated)
            && TryResolveArmReferenceValue(hydrated) is { } hydratedArmId)
        {
            return hydratedArmId;
        }

        if (properties.TryGetValue("source.id", out string? sourceId)
            && TryResolveArmReferenceValue(sourceId) is { } flattenedArmId)
        {
            return flattenedArmId;
        }

        if (properties.TryGetValue("source", out string? sourceJson)
            && !string.IsNullOrWhiteSpace(sourceJson))
        {
            return TryResolveArmReferenceValue(sourceJson);
        }

        return null;
    }

    /// <summary>
    ///     Returns the ARM id to store on graph nodes, preserving inventory selection casing when available.
    /// </summary>
    public static string? ParseGraphStorageArmId(IReadOnlyDictionary<string, string> properties)
    {
        ArgumentNullException.ThrowIfNull(properties);

        string? normalized = Parse(properties);

        if (string.IsNullOrWhiteSpace(normalized))
        {
            return null;
        }

        foreach (string key in new[] { "source.id", InventoryDiagramParentAttachmentPropertyKeys.RestorePointSourceArmId })
        {
            if (!properties.TryGetValue(key, out string? rawValue)
                || string.IsNullOrWhiteSpace(rawValue))
            {
                continue;
            }

            string? resolved = TryResolveArmReferenceValue(rawValue);

            if (string.IsNullOrWhiteSpace(resolved))
            {
                continue;
            }

            if (string.Equals(
                    ArmResourceIdNormalizer.Normalize(resolved),
                    normalized,
                    StringComparison.OrdinalIgnoreCase))
            {
                return key.Equals("source.id", StringComparison.Ordinal)
                    && !rawValue.Trim().StartsWith("{", StringComparison.Ordinal)
                    ? rawValue.Trim()
                    : resolved;
            }
        }

        return normalized;
    }

    private static string? TryResolveArmReferenceValue(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        string trimmed = value.Trim();

        // Parse raw JSON first. Percent-decoding the whole blob first would rewrite sibling
        // escapes such as %22 and corrupt the document before the id can be read.

        if (trimmed.StartsWith("{", StringComparison.Ordinal))
        {
            return TryReadArmIdFromJson(trimmed);
        }

        if (!ArmResourceIdNormalizer.TryDecodePercentEncoded(trimmed, out string working))
        {
            return null;
        }

        if (working.StartsWith("{", StringComparison.Ordinal))
        {
            return TryReadArmIdFromJson(working);
        }

        return NormalizeProtectedComputeResourceId(working);
    }

    private static string? NormalizeProtectedComputeResourceId(string? armId)
    {
        if (string.IsNullOrWhiteSpace(armId) || armId.Contains('%', StringComparison.Ordinal))
        {
            return null;
        }

        string normalized = ArmResourceIdNormalizer.Normalize(armId);

        return IsProtectedComputeResourceId(normalized) ? normalized : null;
    }

    private static bool IsProtectedComputeResourceId(string armId)
    {
        // Restore point sources are resource-group scoped. Each resource type has a name,
        // including the instance name when the source is a VM within a scale set.
        string[] segments = armId.Split('/');

        if (segments.Length is not (9 or 11)
            || segments[0].Length != 0
            || segments[1] != "subscriptions"
            || segments[3] != "resourcegroups"
            || segments[5] != "providers"
            || string.IsNullOrWhiteSpace(segments[2])
            || string.IsNullOrWhiteSpace(segments[4])
            || string.IsNullOrWhiteSpace(segments[8])
            || (segments.Length == 11 && string.IsNullOrWhiteSpace(segments[10])))
        {
            return false;
        }

        string armType = segments.Length == 9
            ? string.Concat(segments[6], "/", segments[7])
            : string.Concat(segments[6], "/", segments[7], "/", segments[9]);

        return InventoryDiagramParentAttachmentClassifier.IsValidParentArmType(
            InventoryDiagramParentAttachmentCategory.RestorePointCollection, armType);
    }

    private static string? TryReadArmIdFromJson(string json)
    {
        // The general blob reader can fall back to the original scalar if its callback rejects it.
        // Recheck that result here before using it as protected-resource evidence.
        string? armId = AzureInventoryArmJsonBlobIdReader.TryReadArmIdFromJson(json, TryResolveArmReferenceValue);

        return NormalizeProtectedComputeResourceId(armId);
    }
}

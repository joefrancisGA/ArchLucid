using System.Globalization;

namespace ArchLucid.Decisioning.Analysis;

/// <summary>Maps declared datastore SKU / replication properties to a redundancy tier (DX-25).</summary>
public static class DatastoreSkuReader
{
    private static readonly string[] SkuPropertyKeys =
    [
        "sku",
        "skuName",
        "replication",
        "accountReplicationType",
        "zoneRedundant",
        "geoRedundant",
        "locationCount",
    ];

    public static bool TryRead(
        IReadOnlyDictionary<string, string> properties,
        out DatastoreSkuTier tier,
        out string observedSku)
    {
        ArgumentNullException.ThrowIfNull(properties);

        tier = default;
        observedSku = string.Empty;

        if (!HasSkuEvidence(properties))
        {
            return false;
        }

        if (TryGetProperty(properties, "locationCount", out string? locationCountText)
            && int.TryParse(locationCountText, NumberStyles.Integer, CultureInfo.InvariantCulture, out int locationCount)
            && locationCount > 1)
        {
            tier = DatastoreSkuTier.MultiRegion;
            observedSku = $"locationCount={locationCount}";

            return true;
        }

        // A false zone or geo flag only means that flag is off. GRS is geo-redundant and not
        // zone-redundant, so a replication SKU is read before a false flag becomes single-region.
        bool sawGeoRedundantFalse = false;

        if (TryGetBooleanProperty(properties, "geoRedundant", out bool geoRedundant))
        {
            if (geoRedundant)
            {
                tier = DatastoreSkuTier.GeoRedundant;
                observedSku = "geoRedundant=true";

                return true;
            }

            sawGeoRedundantFalse = true;
        }

        bool hasZoneRedundancyFlag = TryGetBooleanProperty(properties, "zoneRedundant", out bool zoneRedundant);

        List<string> skuTokens = CollectSkuTokens(properties);

        if (skuTokens.Count > 0)
        {
            DatastoreSkuTier? mappedTier = TryMapSkuTokens(skuTokens, out string mappedSku);

            // A positive zone flag is compatible with a geo SKU. Keep the stronger evidence.
            if (mappedTier is { } skuTier && (!zoneRedundant || skuTier > DatastoreSkuTier.ZoneRedundant))
            {
                tier = skuTier;
                observedSku = mappedSku;

                return true;
            }
        }

        if (zoneRedundant)
        {
            tier = DatastoreSkuTier.ZoneRedundant;
            observedSku = "zoneRedundant=true";

            return true;
        }

        if (sawGeoRedundantFalse)
        {
            tier = DatastoreSkuTier.SingleRegion;
            observedSku = "geoRedundant=false";

            return true;
        }

        if (hasZoneRedundancyFlag)
        {
            tier = DatastoreSkuTier.SingleRegion;
            observedSku = "zoneRedundant=false";

            return true;
        }

        return false;
    }

    private static bool HasSkuEvidence(IReadOnlyDictionary<string, string> properties)
    {
        foreach (string key in SkuPropertyKeys)
        {
            if (TryGetProperty(properties, key, out _))
            {
                return true;
            }
        }

        return false;
    }

    private static List<string> CollectSkuTokens(IReadOnlyDictionary<string, string> properties)
    {
        List<string> tokens = [];

        foreach (string key in new[] { "sku", "skuName", "replication", "accountReplicationType" })
        {
            if (TryGetProperty(properties, key, out string? value))
            {
                tokens.Add(value);
            }
        }

        return tokens;
    }

    private static DatastoreSkuTier? TryMapSkuTokens(IReadOnlyList<string> tokens, out string observedSku)
    {
        observedSku = tokens[0];

        foreach (string token in tokens)
        {
            string normalized = token.Trim();

            if (ContainsSkuToken(normalized, "RAGRS")
                || ContainsSkuToken(normalized, "GRS")
                || StorageRedundancySku.IsGeoZoneRedundant(normalized))
            {
                observedSku = normalized;

                return DatastoreSkuTier.GeoRedundant;
            }

            if (ContainsSkuToken(normalized, "ZRS"))
            {
                observedSku = normalized;

                return DatastoreSkuTier.ZoneRedundant;
            }

            if (ContainsSkuToken(normalized, "LRS"))
            {
                observedSku = normalized;

                return DatastoreSkuTier.SingleRegion;
            }
        }

        return null;
    }

    private static bool ContainsSkuToken(string value, string token) =>
        value.Contains(token, StringComparison.OrdinalIgnoreCase);

    private static bool TryGetProperty(
        IReadOnlyDictionary<string, string> properties,
        string key,
        out string value)
    {
        string wanted = NormalizePropertyKey(key);

        foreach (KeyValuePair<string, string> entry in properties)
        {
            if (!string.Equals(NormalizePropertyKey(entry.Key), wanted, StringComparison.Ordinal))
            {
                continue;
            }

            if (string.IsNullOrWhiteSpace(entry.Value))
            {
                continue;
            }

            value = entry.Value.Trim();

            return true;
        }

        value = string.Empty;

        return false;
    }

    /// <summary>
    ///     The declaration parser stores Terraform attributes as <c>tf.zone_redundant</c>.
    ///     Logical names in this reader are camelCase, such as <c>zoneRedundant</c>.
    /// </summary>
    private static string NormalizePropertyKey(string key)
    {
        string trimmed = key.Trim();

        if (trimmed.StartsWith("tf.", StringComparison.OrdinalIgnoreCase))
        {
            trimmed = trimmed[3..];
        }

        return trimmed.Replace("_", string.Empty, StringComparison.Ordinal).ToLowerInvariant();
    }

    private static bool TryGetBooleanProperty(
        IReadOnlyDictionary<string, string> properties,
        string key,
        out bool value)
    {
        if (!TryGetProperty(properties, key, out string? text))
        {
            value = false;

            return false;
        }

        if (TryNormalizeBooleanToken(text, out value))
        {
            return true;
        }

        value = false;

        return false;
    }

    /// <summary>Parity with <c>GraphJsonScalarReaders.TryNormalizeBooleanString</c> for declaration bags that skip graph ingest.</summary>
    private static bool TryNormalizeBooleanToken(string text, out bool value)
    {
        if (text.Equals("true", StringComparison.OrdinalIgnoreCase)
            || text.Equals("1", StringComparison.OrdinalIgnoreCase)
            || text.Equals("yes", StringComparison.OrdinalIgnoreCase)
            || text.Equals("on", StringComparison.OrdinalIgnoreCase)
            || text.Equals("enabled", StringComparison.OrdinalIgnoreCase))
        {
            value = true;

            return true;
        }

        if (text.Equals("false", StringComparison.OrdinalIgnoreCase)
            || text.Equals("0", StringComparison.OrdinalIgnoreCase)
            || text.Equals("no", StringComparison.OrdinalIgnoreCase)
            || text.Equals("off", StringComparison.OrdinalIgnoreCase)
            || text.Equals("disabled", StringComparison.OrdinalIgnoreCase))
        {
            value = false;

            return true;
        }

        if (bool.TryParse(text, out value))
        {
            return true;
        }

        value = false;

        return false;
    }
}

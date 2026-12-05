using System.Globalization;
using System.Text.Json;

using ArchLucid.Core.Json;

namespace ArchLucid.Core.Billing.AzureMarketplace;

/// <summary>
///     Reads <c>planId</c> and related ChangePlan webhook fields from Marketplace SaaS payloads.
/// </summary>
public static class MarketplaceChangePlanReader
{
    /// <summary>Reads <c>planId</c> when present (string or number, coerced to invariant string).</summary>
    public static bool TryGetPlanId(JsonElement root, out string? planId)
    {
        planId = null;

        if (!TryGetStringPropertyCaseInsensitive(root, "planId", out string? s))
            return false;

        if (string.IsNullOrWhiteSpace(s))
            return false;

        planId = s.Trim();

        return true;
    }

    private static bool TryGetStringPropertyCaseInsensitive(JsonElement root, string propertyName, out string? value)
    {
        foreach (JsonProperty property in root.EnumerateObject())
        {
            if (!string.Equals(property.Name, propertyName, StringComparison.OrdinalIgnoreCase))
                continue;

            if (property.Value.ValueKind == JsonValueKind.Number)
            {
                value = TryReadWholeNumberLongToken(property.Value);

                return value is not null;
            }

            if (property.Value.ValueKind is JsonValueKind.True or JsonValueKind.False)
            {
                value = property.Value.GetRawText();

                return true;
            }

            if (property.Value.ValueKind != JsonValueKind.String)
            {
                value = null;

                return false;
            }

            string? raw = property.Value.GetString();

            if (TryNormalizeBooleanString(raw, out string? normalized))
            {
                value = normalized;

                return true;
            }

            if (!string.IsNullOrWhiteSpace(raw)
                && TryParseWholeNumberLongString(raw.Trim(), out long numericFromString))
            {
                value = numericFromString.ToString(CultureInfo.InvariantCulture);

                return true;
            }

            value = raw;

            return true;
        }

        value = null;

        return false;
    }

    private static string? TryReadWholeNumberLongToken(JsonElement element)
    {
        if (element.ValueKind != JsonValueKind.Number)
        {
            return null;
        }

        if (element.TryGetInt64(out long numeric))
        {
            return numeric.ToString(CultureInfo.InvariantCulture);
        }

        string raw = element.GetRawText();

        if (ExactIntegralNumber.TryParseInt64(raw, out long wholeNumber) && wholeNumber >= 0)
            return wholeNumber.ToString(CultureInfo.InvariantCulture);

        return raw;
    }

    private static bool TryNormalizeBooleanString(string? raw, out string? value)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            value = null;

            return false;
        }

        if (raw.Equals("true", StringComparison.OrdinalIgnoreCase)
            || raw.Equals("1", StringComparison.OrdinalIgnoreCase)
            || raw.Equals("yes", StringComparison.OrdinalIgnoreCase)
            || raw.Equals("on", StringComparison.OrdinalIgnoreCase)
            || raw.Equals("enabled", StringComparison.OrdinalIgnoreCase))
        {
            value = "true";

            return true;
        }

        if (raw.Equals("false", StringComparison.OrdinalIgnoreCase)
            || raw.Equals("0", StringComparison.OrdinalIgnoreCase)
            || raw.Equals("no", StringComparison.OrdinalIgnoreCase)
            || raw.Equals("off", StringComparison.OrdinalIgnoreCase)
            || raw.Equals("disabled", StringComparison.OrdinalIgnoreCase))
        {
            value = "false";

            return true;
        }

        value = null;

        return false;
    }

    private static bool TryParseWholeNumberLongString(string? raw, out long value) =>
        long.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out value)
        || (ExactIntegralNumber.TryParseInt64(raw, out value) && value >= 0);
}

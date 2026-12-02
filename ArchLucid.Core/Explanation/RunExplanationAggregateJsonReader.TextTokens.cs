using System.Globalization;
using System.Text.Json;

using ArchLucid.Core.Json;

namespace ArchLucid.Core.Explanation;

internal static partial class RunExplanationAggregateJsonReader
{
    public static bool TryParseWholeNumberString(string? raw, out int value)
    {
        if (StrictSchemaVersionReader.TryParseWholeNumberString(raw, out value) && value >= 0)
            return true;

        value = default;

        return false;
    }

    public static bool TryReadNonEmptyTextToken(JsonElement element, out string? value)
    {
        if (element.ValueKind == JsonValueKind.String)
        {
            string? raw = element.GetString();

            if (!string.IsNullOrWhiteSpace(raw)
                && JsonBooleanStringReader.TryParseBooleanString(raw, out bool boolean))
            {
                value = boolean ? "true" : "false";

                return !string.IsNullOrWhiteSpace(value);
            }

            if (!string.IsNullOrWhiteSpace(raw)
                && TryParseWholeNumberString(raw.Trim(), out int numericFromString))
            {
                value = numericFromString.ToString(CultureInfo.InvariantCulture);

                return !string.IsNullOrWhiteSpace(value);
            }

            value = raw;

            return !string.IsNullOrWhiteSpace(value);
        }

        if (element.ValueKind == JsonValueKind.Number)
        {
            if (element.TryGetInt64(out long numeric))
            {

                if (numeric < 0)
                {
                    value = null;

                    return false;
                }

                value = numeric.ToString(CultureInfo.InvariantCulture);

                return !string.IsNullOrWhiteSpace(value);
            }

            if (TryReadWholeNumber(element, out int wholeNumber))
            {
                value = wholeNumber.ToString(CultureInfo.InvariantCulture);

                return !string.IsNullOrWhiteSpace(value);
            }

            value = null;

            return false;
        }

        if (element.ValueKind is JsonValueKind.True or JsonValueKind.False)
        {
            value = element.GetRawText();

            return !string.IsNullOrWhiteSpace(value);
        }

        value = null;

        return false;
    }

    public static bool TryParseBooleanString(string? raw, out bool value) =>
        JsonBooleanStringReader.TryParseBooleanString(raw, out value);
}

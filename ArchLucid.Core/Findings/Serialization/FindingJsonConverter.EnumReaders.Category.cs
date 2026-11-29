using System.Globalization;
using System.Text.Json;

using ArchLucid.Contracts.Findings;

namespace ArchLucid.Core.Findings.Serialization;

public sealed partial class FindingJsonConverter
{
    private static FindingEnforcementTier ReadEnforcementTierFromString(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            throw new JsonException("Finding enforcement tier value is required.");

        if (int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out int numeric)
            || TryParseWholeNumberString(raw, out numeric))
        {
            if (!global::ArchLucid.Contracts.Serialization.DefinedEnum.TryParse(numeric.ToString(global::System.Globalization.CultureInfo.InvariantCulture), ignoreCase: false, out FindingEnforcementTier ordinalValue))
                throw new JsonException($"Unknown finding enforcement tier value '{raw}'.");

            return ordinalValue;
        }

        if (global::ArchLucid.Contracts.Serialization.DefinedEnum.TryParse(raw, ignoreCase: true, out FindingEnforcementTier parsed))
            return parsed;

        throw new JsonException($"Unknown finding enforcement tier value '{raw}'.");
    }

    private static FindingEnforcementTier ReadEnforcementTier(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Number && TryReadWholeNumberInt32(element, out int numeric))
        {
            if (!global::ArchLucid.Contracts.Serialization.DefinedEnum.TryParse(numeric.ToString(global::System.Globalization.CultureInfo.InvariantCulture), ignoreCase: false, out FindingEnforcementTier ordinalValue))
                throw new JsonException($"Unknown finding enforcement tier value '{numeric}'.");

            return ordinalValue;
        }

        if (element.ValueKind != JsonValueKind.String)
            throw new JsonException("Expected string or number for finding enforcement tier.");

        string? raw = element.GetString();

        if (string.IsNullOrWhiteSpace(raw))
            throw new JsonException("Finding enforcement tier value is required.");

        return ReadEnforcementTierFromString(raw);
    }

    private static FindingClassification? ReadClassification(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Number && TryReadWholeNumberInt32(element, out int numeric))
        {
            if (!global::ArchLucid.Contracts.Serialization.DefinedEnum.TryParse(numeric.ToString(global::System.Globalization.CultureInfo.InvariantCulture), ignoreCase: false, out FindingClassification ordinalValue))
                throw new JsonException($"Unknown finding classification value '{numeric}'.");

            return ordinalValue;
        }

        if (element.ValueKind != JsonValueKind.String)
            throw new JsonException("Expected string or number for finding classification.");

        string? raw = element.GetString();

        if (string.IsNullOrWhiteSpace(raw))
            throw new JsonException("Finding classification value is required.");

        if (int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out int numericFromString)
            || TryParseWholeNumberString(raw, out numericFromString))
        {
            if (!global::ArchLucid.Contracts.Serialization.DefinedEnum.TryParse(numericFromString.ToString(global::System.Globalization.CultureInfo.InvariantCulture), ignoreCase: false, out FindingClassification ordinalValue))
                throw new JsonException($"Unknown finding classification value '{raw}'.");

            return ordinalValue;
        }

        if (global::ArchLucid.Contracts.Serialization.DefinedEnum.TryParse(raw, ignoreCase: true, out FindingClassification parsed))
            return parsed;

        throw new JsonException($"Unknown finding classification value '{raw}'.");
    }
}

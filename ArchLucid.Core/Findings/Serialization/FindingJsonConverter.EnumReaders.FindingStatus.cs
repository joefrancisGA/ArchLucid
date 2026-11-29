using System.Globalization;
using System.Text.Json;

using ArchLucid.Contracts.Findings;

namespace ArchLucid.Core.Findings.Serialization;

public sealed partial class FindingJsonConverter
{
    private static FindingTreatment? ReadTreatment(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Number && TryReadWholeNumberInt32(element, out int numeric))
        {
            if (!global::ArchLucid.Contracts.Serialization.DefinedEnum.TryParse(numeric.ToString(global::System.Globalization.CultureInfo.InvariantCulture), ignoreCase: false, out FindingTreatment ordinalValue))
                throw new JsonException($"Unknown finding treatment value '{numeric}'.");

            return ordinalValue;
        }

        if (element.ValueKind != JsonValueKind.String)
            throw new JsonException("Expected string or number for finding treatment.");

        string? raw = element.GetString();

        if (string.IsNullOrWhiteSpace(raw))
            throw new JsonException("Finding treatment value is required.");

        if (int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out int numericFromString)
            || TryParseWholeNumberString(raw, out numericFromString))
        {
            if (!global::ArchLucid.Contracts.Serialization.DefinedEnum.TryParse(numericFromString.ToString(global::System.Globalization.CultureInfo.InvariantCulture), ignoreCase: false, out FindingTreatment ordinalValue))
                throw new JsonException($"Unknown finding treatment value '{raw}'.");

            return ordinalValue;
        }

        if (global::ArchLucid.Contracts.Serialization.DefinedEnum.TryParse(raw, ignoreCase: true, out FindingTreatment parsed))
            return parsed;

        throw new JsonException($"Unknown finding treatment value '{raw}'.");
    }

    private static FindingHumanReviewStatus ReadHumanReviewStatus(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Number && TryReadWholeNumberInt32(element, out int numeric))
        {
            if (!global::ArchLucid.Contracts.Serialization.DefinedEnum.TryParse(numeric.ToString(global::System.Globalization.CultureInfo.InvariantCulture), ignoreCase: false, out FindingHumanReviewStatus ordinalValue))
                throw new JsonException($"Unknown finding human review status value '{numeric}'.");

            return ordinalValue;
        }

        if (element.ValueKind != JsonValueKind.String)
            throw new JsonException("Expected string or number for finding human review status.");

        string? raw = element.GetString();

        if (string.IsNullOrWhiteSpace(raw))
            throw new JsonException("Finding human review status value is required.");

        if (int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out int numericFromString)
            || TryParseWholeNumberString(raw, out numericFromString))
        {
            if (!global::ArchLucid.Contracts.Serialization.DefinedEnum.TryParse(numericFromString.ToString(global::System.Globalization.CultureInfo.InvariantCulture), ignoreCase: false, out FindingHumanReviewStatus ordinalValue))
                throw new JsonException($"Unknown finding human review status value '{raw}'.");

            return ordinalValue;
        }

        if (global::ArchLucid.Contracts.Serialization.DefinedEnum.TryParse(raw, ignoreCase: true, out FindingHumanReviewStatus parsed))
            return parsed;

        throw new JsonException($"Unknown finding human review status value '{raw}'.");
    }
}

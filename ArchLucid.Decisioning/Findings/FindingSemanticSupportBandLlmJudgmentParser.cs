using System.Text.Json;

using ArchLucid.Contracts.Findings;

namespace ArchLucid.Decisioning.Findings;

/// <summary>Parses the ADR 0099 finalize LLM judge JSON envelope. Unknown or empty payloads return null.</summary>
public static class FindingSemanticSupportBandLlmJudgmentParser
{
    public static FindingSemanticSupportBand? TryParse(string? rawJson)
    {
        if (string.IsNullOrWhiteSpace(rawJson))
            return null;

        try
        {
            using JsonDocument document = JsonDocument.Parse(rawJson);

            JsonElement root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object
                || !root.TryGetProperty("band", out JsonElement bandElement)
                || bandElement.ValueKind != JsonValueKind.String)
                return null;

            string? bandText = bandElement.GetString();

            if (string.IsNullOrWhiteSpace(bandText))
                return null;

            if (global::ArchLucid.Contracts.Serialization.DefinedEnum.TryParse(bandText.Trim(), ignoreCase: true, out FindingSemanticSupportBand band)
                && band is FindingSemanticSupportBand.Supported
                    or FindingSemanticSupportBand.Unchecked
                    or FindingSemanticSupportBand.Unsupported)
            {
                return band;
            }

            return null;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}

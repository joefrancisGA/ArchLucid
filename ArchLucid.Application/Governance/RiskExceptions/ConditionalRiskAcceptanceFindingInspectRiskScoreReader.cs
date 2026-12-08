using System.Text.Json;

using ArchLucid.Contracts.Findings;

namespace ArchLucid.Application.Governance;

internal static class ConditionalRiskAcceptanceFindingInspectRiskScoreReader
{
    internal static int? TryRead(FindingInspectResponse inspect)
    {
        ArgumentNullException.ThrowIfNull(inspect);

        int? payloadRisk = TryReadFromTypedPayload(inspect.TypedPayload);

        if (payloadRisk is not null)
            return payloadRisk;

        if (!inspect.SeverityStored)
            return null;

        return ConditionalRiskAcceptanceObservedEvidenceAssembler.MapSeverityToRiskScore(inspect.Severity);
    }

    private static int? TryReadFromTypedPayload(JsonElement? typedPayload)
    {
        if (typedPayload is not { } payload || payload.ValueKind != JsonValueKind.Object)
            return null;

        if (TryReadIntProperty(payload, "riskScore", out int riskScore))
            return riskScore;

        if (TryReadIntProperty(payload, "risk", out int risk))
            return risk;

        return null;
    }

    private static bool TryReadIntProperty(JsonElement payload, string propertyName, out int value)
    {
        value = default;

        if (!payload.TryGetProperty(propertyName, out JsonElement element))
            return false;

        if (element.TryGetInt32(out value))
            return true;

        if (element.ValueKind == JsonValueKind.Number && element.TryGetDouble(out double numeric))
        {
            value = (int)Math.Round(numeric, MidpointRounding.AwayFromZero);
            return true;
        }

        return false;
    }
}
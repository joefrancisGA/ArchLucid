using System.Globalization;
using System.Text.Json;

namespace ArchLucid.Cli.Commands;

internal static partial class PilotProofPacketGovernanceArtifacts
{
    /// <summary>
    ///     Extracts a buyer-safe governed-finding coverage summary sub-object from the
    ///     <c>governedFindingCoverage</c> element of the pilot-run-deltas JSON.
    ///     Returns a "not available" placeholder when the element is absent or the run has no findings.
    /// </summary>
    private static Dictionary<string, object?> BuildGovernedCoverageSummary(JsonElement? coverage)
    {
        if (coverage is null || coverage.Value.ValueKind == JsonValueKind.Null)
            return UnavailableCoverage("Governed finding coverage not included in this run's pilot-run-deltas response.");

        JsonElement el = coverage.Value;
        if (el.ValueKind != JsonValueKind.Object
            || !el.TryGetProperty("isAvailable", out JsonElement available)
            || available.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
        {
            return UnavailableCoverage("Not available — the response did not supply a usable governed finding coverage object.");
        }

        if (available.ValueKind == JsonValueKind.False)
            return UnavailableCoverage("Not available — run has no decision-grade findings.");

        if (!TryReadCoverageCount(el, "totalDecisionGradeCount", out int total)
            || !TryReadCoverageCount(el, "totalChecklistCoverageCount", out int checklist)
            || !TryReadCoverageCount(el, "governedCount", out int governed)
            || !TryReadCoverageCount(el, "advisoryCount", out int advisory)
            || !TryReadCoverageCount(el, "withPolicyRuleCount", out int withPolicyRule)
            || !TryReadCoverageCount(el, "withEvidenceRefsCount", out int withEvidenceRefs))
        {
            return UnavailableCoverage("Not available — one or more governed finding counts are missing or invalid.");
        }

        double? pct = el.TryGetProperty("governedPercentage", out JsonElement pctEl)
            && pctEl.ValueKind == JsonValueKind.Number
            && pctEl.TryGetDouble(out double p)
            && double.IsFinite(p) ? p : null;

        string pctLabel = pct.HasValue
            ? FormattableString.Invariant($"{pct.Value:F1}%")
            : "n/a";

        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["isAvailable"] = true,
            ["totalDecisionGradeCount"] = total,
            ["totalChecklistCoverageCount"] = checklist,
            ["governedCount"] = governed,
            ["advisoryCount"] = advisory,
            ["withPolicyRuleCount"] = withPolicyRule,
            ["withEvidenceRefsCount"] = withEvidenceRefs,
            ["governedPercentage"] = pct,
            ["governedPercentageLabel"] = pctLabel,
            ["explanation"] =
                $"Decision-grade: {total}; checklist coverage: {checklist}. " +
                $"{governed} of {total} decision-grade findings ({pctLabel}) are governance-blocking " +
                $"(PolicyViolation tier). {advisory} are advisory-only and excluded from the pre-commit gate. " +
                $"{withPolicyRule} carry a policy-rule trace; {withEvidenceRefs} have evidence references.",
        };
    }

    private static Dictionary<string, object?> UnavailableCoverage(string note) =>
        new(StringComparer.Ordinal)
        {
            ["isAvailable"] = false,
            ["note"] = note,
        };

    private static bool TryReadCoverageCount(JsonElement coverage, string propertyName, out int count)
    {
        count = 0;
        return coverage.TryGetProperty(propertyName, out JsonElement property)
            && property.ValueKind == JsonValueKind.Number
            && property.TryGetInt32(out count)
            && count >= 0;
    }
}

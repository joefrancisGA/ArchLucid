using System.Globalization;
using System.Text;

using ArchLucid.Application.Exports;
using ArchLucid.Contracts.Roi;

namespace ArchLucid.Application.Roi;

/// <summary>Formats a one-page sponsor ROI board pack as Markdown (no LLM calls).</summary>
public static class SponsorRoiBoardPackMarkdownBuilder
{
    /// <summary>Builds the board-pack Markdown body from a summary response.</summary>
    public static string Build(
        string tenantDisplayName,
        DateTime generatedUtc,
        SponsorRoiSummaryResponse summary,
        string? traceId)
    {
        ArgumentNullException.ThrowIfNull(summary);

        string tenant = string.IsNullOrWhiteSpace(tenantDisplayName)
            ? "Tenant name was not stored."
            : tenantDisplayName.Trim();
        StringBuilder sb = new();

        sb.AppendLine("# Sponsor ROI — Board Pack");
        sb.AppendLine();
        sb.AppendLine($"**Tenant:** {tenant}");
        sb.AppendLine($"**Generated (UTC):** {generatedUtc.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)} Z");
        sb.AppendLine($"**Systems in scope:** {summary.SystemCount.ToString(CultureInfo.InvariantCulture)}");
        sb.AppendLine(
            $"**Savings pricing basis:** {summary.SavingsPricingBasis} (EA discount multiplier {summary.EaDiscountMultiplier.ToString("0.####", CultureInfo.InvariantCulture)})");

        if (!string.IsNullOrWhiteSpace(summary.SavingsPricingBasisDescription))
            sb.AppendLine($"**Pricing basis note:** {summary.SavingsPricingBasisDescription.Trim()}");

        if (!string.IsNullOrWhiteSpace(summary.CostEvidenceFreshnessStatus))
        {
            sb.AppendLine(
                $"**Cost evidence freshness:** {summary.CostEvidenceFreshnessStatus} (stale after {summary.CostEvidenceStaleAfterDays.ToString(CultureInfo.InvariantCulture)} days)");
        }

        sb.AppendLine();
        sb.AppendLine($"## Estimated savings: {FormatUsd(summary.TotalEstimatedUsdSavings)}");
        sb.AppendLine();
        sb.AppendLine($"**Sponsor ROI honesty:** {SendableExportCoverComposer.SponsorRoiNonSummingHeadlineLine}");
        sb.AppendLine($"**Policy influence:** {SendableExportCoverComposer.PolicyPackInfluenceHonestyLine}");
        sb.AppendLine();
        sb.AppendLine("## Top systemic issues");
        sb.AppendLine();

        if (summary.TopSystemicIssues.Count == 0)
        {
            sb.AppendLine("_No recurring finding themes were stored in the latest committed runs._");
        }
        else
        {
            sb.AppendLine("| Category | Severity | Count |");
            sb.AppendLine("| --- | --- | ---: |");

            foreach (SystemicIssueSummary issue in summary.TopSystemicIssues.Take(5))
            {
                sb.AppendLine(
                    $"| {EscapeCell(issue.Category, "Category was not stored.")} | {EscapeCell(issue.Severity, "Severity was not stored.")} | {issue.Count.ToString(CultureInfo.InvariantCulture)} |");
            }
        }

        sb.AppendLine();
        sb.AppendLine("## Latest run per system");
        sb.AppendLine();
        sb.AppendLine("| System | Latest run | Committed (UTC) | Est. savings (USD) |");
        sb.AppendLine("| --- | --- | --- | ---: |");

        if (summary.Systems.Count == 0)
        {
            sb.AppendLine("| Systems were stored empty. | — | — | — |");
        }

        foreach (SystemLatestRunRoi system in summary.Systems.OrderByDescending(static s => s.CommittedUtc))
        {
            string committed = system.CommittedUtc.HasValue
                ? system.CommittedUtc.Value.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)
                : "Committed time was not stored.";

            string savings = system.EstimatedUsdSavings.HasValue
                ? FormatUsd(system.EstimatedUsdSavings.Value)
                : "Estimated savings was not stored.";

            sb.AppendLine(
                $"| {EscapeCell(system.SystemName, "System name was not stored.")} | `{EscapeCell(system.RunId, "Review id was not stored.")}` | {committed} | {savings} |");
        }

        sb.AppendLine();

        if (traceId is null)
        {
            sb.AppendLine("---");
            sb.AppendLine();
            sb.AppendLine("_Support trace ID was not stored._");
        }
        else if (traceId.Length == 0)
        {
            sb.AppendLine("---");
            sb.AppendLine();
            sb.AppendLine("_Support trace ID was stored empty._");
        }
        else
        {
            sb.AppendLine("---");
            sb.AppendLine();
            sb.AppendLine($"_Support trace ID: `{traceId.Trim()}`_");
        }

        return sb.ToString();
    }

    internal static string FormatUsd(decimal amount) =>
        amount.ToString("C0", CultureInfo.GetCultureInfo("en-US"));

    private static string EscapeCell(string value, string notStoredLabel)
    {
        if (value is null)
            return notStoredLabel;

        if (value.Length == 0)
            return notStoredLabel.Replace(" was not stored.", " was stored empty.", StringComparison.Ordinal);

        if (string.IsNullOrWhiteSpace(value))
            return notStoredLabel;

        return value.Replace("|", "/", StringComparison.Ordinal).ReplaceLineEndings(" ");
    }
}

using System.Globalization;
using System.Text;

using ArchLucid.ArtifactSynthesis.FindingVerification.Models;
using ArchLucid.ArtifactSynthesis.Sanitization;

namespace ArchLucid.ArtifactSynthesis.FindingVerification;

public static class FindingVerificationReportMarkdownRenderer
{
    public static string Render(FindingVerificationReportDocumentModel model)
    {
        ArgumentNullException.ThrowIfNull(model);

        StringBuilder builder = new();
        builder.AppendLine("# Finding verification report");
        builder.AppendLine();
        builder.AppendLine("Linked to the sealed architecture package; does not mutate `ManifestHash`.");
        builder.AppendLine();
        builder.AppendLine("## Package reference");
        builder.AppendLine($"- Run ID: `{model.RunId:D}`");
        builder.AppendLine($"- Report ID: `{model.ReportId:D}`");
        builder.AppendLine($"- Source manifest hash: `{model.SourceManifestHash}`");
        builder.AppendLine($"- Report hash: `{model.ReportHash}`");
        builder.AppendLine($"- Created (UTC): {model.CreatedUtc:O}");

        if (model.VerificationFindingsSnapshotId is Guid verificationSnapshotId)
        {
            builder.AppendLine($"- Verification findings snapshot: `{verificationSnapshotId:D}`");
        }
        else
        {
            builder.AppendLine("- Verification findings snapshot: Findings snapshot id was not stored.");
        }

        builder.AppendLine();
        builder.AppendLine("## Confirmed findings summary");
        AppendSummaryLines(builder, model.Summary);
        builder.AppendLine();
        builder.AppendLine("## Per-finding results");
        builder.AppendLine("| Finding ID | Title | Severity | Status | Trace | Evidence beside finding |");
        builder.AppendLine("| --- | --- | --- | --- | --- | --- |");

        foreach (FindingVerificationReportFindingRow finding in model.Findings)
        {
            builder.Append('|');
            builder.Append(EscapeCell(finding.FindingId, "Finding ID"));
            builder.Append('|');
            builder.Append(EscapeCell(finding.Title, "Title"));
            builder.Append('|');
            builder.Append(EscapeCell(finding.Severity, "Severity"));
            builder.Append('|');
            builder.Append(EscapeCell(finding.Status, "Status"));
            builder.Append('|');
            builder.Append(EscapeCell(finding.TraceText, "Trace"));
            builder.Append('|');
            builder.Append(EscapeCell(finding.StandaloneEvidenceSentence, "Evidence beside finding"));
            builder.AppendLine("|");
        }

        var provenance = model.Findings.Where(finding => !string.IsNullOrWhiteSpace(finding.IndependentVerification)).ToList();
        if (provenance.Count > 0)
        {
            builder.AppendLine();
            builder.AppendLine("## Verification provenance from the source findings");
            foreach (FindingVerificationReportFindingRow finding in provenance)
                builder.AppendLine($"- {EscapeCell(finding.FindingId, "Finding ID")}: {EscapeCell(finding.IndependentVerification, "Verification")}");
        }

        string? provenanceJson = FindingVerificationReportProvenanceExportJson.RenderDocumentSection(model.Findings);
        if (provenanceJson is not null)
        {
            builder.AppendLine();
            builder.AppendLine("## Machine-readable verification provenance (schema version 1)");
            builder.AppendLine("```json");
            builder.AppendLine(provenanceJson);
            builder.AppendLine("```");
        }

        if (model.DecisionGradeVerification is not null)
        {
            AppendDecisionGradeVerification(builder, model.DecisionGradeVerification);
        }

        return builder.ToString();
    }

    private static void AppendDecisionGradeVerification(
        StringBuilder builder,
        DecisionGradeVerificationExportSection section)
    {
        builder.AppendLine();
        builder.AppendLine("## Decision-grade verification");
        builder.AppendLine($"- Evidence basis: {EscapeCell(section.EvidenceBasis, "Evidence basis")}");

        if (section.VerificationPassExists)
        {
            builder.AppendLine(
                $"- Independently verified: {section.IndependentlyVerifiedCount} of {section.TotalDecisionGradeFindings} decision-grade findings. Model self-check is not counted as verified.");
        }

        foreach (string line in section.FindingLines)
        {
            builder.AppendLine($"- {EscapeCell(line, "Finding verification")}");
        }
    }

    private static void AppendSummaryLines(StringBuilder builder, Core.Findings.FindingVerificationReportConfirmedRateSummary summary)
    {
        builder.AppendLine($"- Total findings scored: {summary.TotalResults}");
        builder.AppendLine($"- Materialized: {summary.MaterializedCount}");
        builder.AppendLine($"- Mitigated: {summary.MitigatedCount}");
        builder.AppendLine($"- Not observed: {summary.NotObservedCount}");
        builder.AppendLine($"- Not verifiable: {summary.NotVerifiableCount}");

        if (summary.ConfirmedRate is double rate)
        {
            builder.AppendLine(
                $"- **Findings confirmed rate:** {rate.ToString("P1", CultureInfo.InvariantCulture)} "
                + $"(basis: {summary.ConfirmedNumerator}/{summary.VerifiableDenominator} verifiable findings; "
                + "excludes Not verifiable from denominator)");
        }
        else
        {
            builder.AppendLine("- **Findings confirmed rate:** not computed (no verifiable findings in this report)");
        }
    }

    private static string EscapeCell(string? value, string fieldName)
    {
        if (value is null)
        {
            return $"{fieldName} was not stored.";
        }

        string sanitized = LlmArtifactFreeTextSanitizer.Sanitize(value);

        if (string.IsNullOrWhiteSpace(sanitized))
        {
            return $"{fieldName} was stored empty.";
        }

        return sanitized
            .Replace("|", "/", StringComparison.Ordinal)
            .ReplaceLineEndings(" ");
    }
}

using System.Globalization;

using ArchLucid.ArtifactSynthesis.Docx;
using ArchLucid.ArtifactSynthesis.FindingVerification.Models;
using ArchLucid.ArtifactSynthesis.Sanitization;
using ArchLucid.Core.Findings;

namespace ArchLucid.ArtifactSynthesis.FindingVerification;

/// <summary>One source for report wording, order, provenance and missing-value semantics.</summary>
internal static class FindingVerificationDocxContent
{
    internal static void Write(IFindingVerificationDocxBody body, FindingVerificationReportDocumentModel model)
    {
        body.AddHeading("Finding verification report");
        body.AddBodyText("Linked to the sealed architecture package; does not mutate ManifestHash.");
        body.AddSpacer();

        body.AddHeading("Package reference", DocxStyleIds.Heading2);
        body.AddSimpleTable(
            [
                ("Run ID", model.RunId.ToString("D")),
                ("Report ID", model.ReportId.ToString("D")),
                ("Source manifest hash", SanitizeFindingCell(model.SourceManifestHash, "Source manifest hash")),
                ("Report hash", SanitizeFindingCell(model.ReportHash, "Report hash")),
                ("Created (UTC)", model.CreatedUtc.ToString("O", CultureInfo.InvariantCulture)),
                (
                    "Verification findings snapshot",
                    model.VerificationFindingsSnapshotId?.ToString("D") ?? "Findings snapshot id was not stored."),
            ]);

        body.AddSpacer();
        body.AddHeading("Confirmed findings summary", DocxStyleIds.Heading2);
        AppendSummary(body, model.Summary);
        body.AddSpacer();

        body.AddHeading("Per-finding results", DocxStyleIds.Heading2);
        body.AddFiveColumnTable(
            ("Finding ID", "Title", "Severity", "Status", "Trace"),
            model.Findings
                .Select(finding => (
                    SanitizeFindingCell(finding.FindingId, "Finding id"),
                    SanitizeFindingCell(finding.Title, "Title"),
                    SanitizeFindingCell(finding.Severity, "Severity"),
                    SanitizeFindingCell(finding.Status, "Status"),
                    SanitizeFindingCell(finding.TraceText, "Trace")))
                .ToList());

        List<FindingVerificationReportFindingRow> provenance = model.Findings
            .Where(finding => !string.IsNullOrWhiteSpace(finding.IndependentVerification))
            .ToList();
        if (provenance.Count > 0)
        {
            body.AddSpacer();
            body.AddHeading("Verification provenance from the source findings", DocxStyleIds.Heading2);
            body.AddSimpleTable(provenance.Select(finding => (
                SanitizeFindingCell(finding.FindingId, "Finding id"),
                SanitizeFindingCell(finding.IndependentVerification, "Verification"))).ToList());
        }

        string? provenanceJson = FindingVerificationReportProvenanceExportJson.RenderDocumentSection(model.Findings);
        if (provenanceJson is not null)
        {
            body.AddSpacer();
            body.AddHeading(
                "Machine-readable verification provenance (schema version 1)",
                DocxStyleIds.Heading2);
            body.AddBodyText(provenanceJson);
        }

        if (model.DecisionGradeVerification is not null)
        {
            AppendDecisionGradeVerification(body, model.DecisionGradeVerification);
        }
    }

    private static string SanitizeFindingCell(string? text, string fieldLabel)
    {
        if (text is null)
        {
            return $"{fieldLabel} was not stored.";
        }

        string sanitized = LlmArtifactFreeTextSanitizer.Sanitize(text);

        if (sanitized.Length == 0 || string.IsNullOrWhiteSpace(sanitized))
        {
            return $"{fieldLabel} was stored empty.";
        }

        return sanitized;
    }

    private static void AppendSummary(
        IFindingVerificationDocxBody body,
        FindingVerificationReportConfirmedRateSummary summary)
    {
        body.AddBulletList(
            [
                $"Total findings scored: {summary.TotalResults}",
                $"Materialized: {summary.MaterializedCount}",
                $"Mitigated: {summary.MitigatedCount}",
                $"Not observed: {summary.NotObservedCount}",
                $"Not verifiable: {summary.NotVerifiableCount}",
            ]);

        if (summary.ConfirmedRate is double rate)
        {
            body.AddBodyText(
                $"Findings confirmed rate: {rate.ToString("P1", CultureInfo.InvariantCulture)} "
                + $"(basis: {summary.ConfirmedNumerator}/{summary.VerifiableDenominator} verifiable findings; "
                + "excludes Not verifiable from denominator)");
        }
        else
        {
            body.AddBodyText(
                "Findings confirmed rate: not computed (no verifiable findings in this report)");
        }
    }

    private static void AppendDecisionGradeVerification(
        IFindingVerificationDocxBody body,
        DecisionGradeVerificationExportSection section)
    {
        body.AddSpacer();
        body.AddHeading("Decision-grade verification", DocxStyleIds.Heading2);
        List<string> lines =
        [
            $"Evidence basis: {SanitizeFindingCell(section.EvidenceBasis, "Evidence basis")}",
        ];

        if (section.VerificationPassExists)
        {
            lines.Add(
                $"Independently verified: {section.IndependentlyVerifiedCount} of {section.TotalDecisionGradeFindings} decision-grade findings. Model self-check is not counted as verified.");
        }

        foreach (string line in section.FindingLines)
        {
            lines.Add(SanitizeFindingCell(line, "Finding verification"));
        }

        body.AddBulletList(lines);
    }
}

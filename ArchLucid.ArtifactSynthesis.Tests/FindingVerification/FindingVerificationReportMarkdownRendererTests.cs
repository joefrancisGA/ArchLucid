using ArchLucid.ArtifactSynthesis.FindingVerification;
using ArchLucid.ArtifactSynthesis.FindingVerification.Models;
using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Findings;

using FluentAssertions;

namespace ArchLucid.ArtifactSynthesis.Tests.FindingVerification;

[Trait("Category", "Unit")]
public sealed class FindingVerificationReportMarkdownRendererTests
{
    [Fact]
    public void Render_includes_confirmed_rate_and_finding_rows()
    {
        Guid reportId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        Guid runId = Guid.Parse("22222222-2222-2222-2222-222222222222");

        FindingVerificationReportDocumentModel model = new()
        {
            ReportId = reportId,
            RunId = runId,
            SourceManifestHash = "sha256-sealed",
            ReportHash = "sha256-report",
            CreatedUtc = new DateTime(2026, 9, 8, 12, 0, 0, DateTimeKind.Utc),
            Summary = new FindingVerificationReportConfirmedRateSummary
            {
                TotalResults = 2,
                MaterializedCount = 1,
                MitigatedCount = 1,
                NotObservedCount = 0,
                NotVerifiableCount = 0,
                VerifiableDenominator = 2,
                ConfirmedNumerator = 2,
                ConfirmedRate = 1.0,
            },
            Findings =
            [
                new FindingVerificationReportFindingRow
                {
                    FindingId = "finding-a",
                    Title = "Public storage",
                    Severity = "Critical",
                    Status = "Materialized",
                    TraceText = "RV-003 matched",
                },
            ],
        };

        string markdown = FindingVerificationReportMarkdownRenderer.Render(model);

        markdown.Should().Contain("Finding verification report");
        markdown.Should().Contain(runId.ToString("D"));
        markdown.Should().Contain("100.0 %");
        markdown.Should().Contain("finding-a");
        markdown.Should().Contain("RV-003 matched");
    }

    [Fact]
    public void Render_uses_not_stored_label_for_blank_table_cells()
    {
        FindingVerificationReportDocumentModel model = new()
        {
            ReportId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
            RunId = Guid.Parse("22222222-2222-2222-2222-222222222222"),
            SourceManifestHash = "sha256-sealed",
            ReportHash = "sha256-report",
            CreatedUtc = new DateTime(2026, 9, 8, 12, 0, 0, DateTimeKind.Utc),
            Summary = new FindingVerificationReportConfirmedRateSummary { TotalResults = 1, MaterializedCount = 1 },
            Findings =
            [
                new FindingVerificationReportFindingRow
                {
                    FindingId = "finding-a",
                    Title = "",
                    Severity = null,
                    Status = "Materialized",
                    TraceText = "RV-003 matched",
                },
            ],
        };

        string markdown = FindingVerificationReportMarkdownRenderer.Render(model);

        markdown.Should().Contain("Title was stored empty.");
        markdown.Should().NotContain("Value was not stored.");
    }

    [Fact]
    public void Render_lists_findings_snapshot_id_honesty_when_missing()
    {
        FindingVerificationReportDocumentModel model = new()
        {
            ReportId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
            RunId = Guid.Parse("22222222-2222-2222-2222-222222222222"),
            SourceManifestHash = "sha256-sealed",
            ReportHash = "sha256-report",
            CreatedUtc = new DateTime(2026, 9, 8, 12, 0, 0, DateTimeKind.Utc),
            VerificationFindingsSnapshotId = null,
            Summary = new FindingVerificationReportConfirmedRateSummary { TotalResults = 0 },
            Findings = [],
        };

        string markdown = FindingVerificationReportMarkdownRenderer.Render(model);

        markdown.Should().Contain("Findings snapshot id was not stored.");
    }

    [Fact]
    public void Render_uses_field_specific_not_stored_labels_for_null_cells()
    {
        FindingVerificationReportDocumentModel model = new()
        {
            ReportId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
            RunId = Guid.Parse("22222222-2222-2222-2222-222222222222"),
            SourceManifestHash = "sha256-sealed",
            ReportHash = "sha256-report",
            CreatedUtc = new DateTime(2026, 9, 8, 12, 0, 0, DateTimeKind.Utc),
            Summary = new FindingVerificationReportConfirmedRateSummary { TotalResults = 1, MaterializedCount = 1 },
            Findings =
            [
                new FindingVerificationReportFindingRow
                {
                    FindingId = "finding-a",
                    Title = null,
                    Severity = "Critical",
                    Status = "Materialized",
                    TraceText = "RV-003 matched",
                },
            ],
        };

        string markdown = FindingVerificationReportMarkdownRenderer.Render(model);

        markdown.Should().Contain("Title was not stored.");
    }

    [Fact]
    public void Render_strips_control_chars_from_finding_table_cells()
    {
        const string titleWithControlChar = "Public\u0001 storage";

        FindingVerificationReportDocumentModel model = new()
        {
            ReportId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
            RunId = Guid.Parse("22222222-2222-2222-2222-222222222222"),
            SourceManifestHash = "sha256-sealed",
            ReportHash = "sha256-report",
            CreatedUtc = new DateTime(2026, 9, 8, 12, 0, 0, DateTimeKind.Utc),
            Summary = new FindingVerificationReportConfirmedRateSummary
            {
                TotalResults = 1,
                MaterializedCount = 1,
            },
            Findings =
            [
                new FindingVerificationReportFindingRow
                {
                    FindingId = "finding-a",
                    Title = titleWithControlChar,
                    Severity = "Critical",
                    Status = "Materialized",
                    TraceText = "RV-003 matched",
                },
            ],
        };

        string markdown = FindingVerificationReportMarkdownRenderer.Render(model);

        markdown.Should().Contain("Public storage");
        markdown.Should().NotContain("\u0001");
    }

    [Theory]
    [InlineData("\r")]
    [InlineData("\r\n")]
    [InlineData("\n")]
    public void Render_keeps_finding_table_and_evidence_rows_on_one_line(string ending)
    {
        FindingVerificationReportDocumentModel model = new()
        {
            ReportId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
            RunId = Guid.Parse("22222222-2222-2222-2222-222222222222"),
            SourceManifestHash = "sha256-sealed",
            ReportHash = "sha256-report",
            CreatedUtc = new DateTime(2026, 9, 8, 12, 0, 0, DateTimeKind.Utc),
            Summary = new FindingVerificationReportConfirmedRateSummary { TotalResults = 1 },
            Findings =
            [
                new FindingVerificationReportFindingRow
                {
                    FindingId = "finding-a",
                    Title = $"First{ending}Second",
                    Severity = "Critical",
                    Status = "Materialized",
                    TraceText = "Trace A|B",
                    IndependentVerification = $"Evidence{ending}confirmed",
                },
            ],
        };

        string markdown = FindingVerificationReportMarkdownRenderer.Render(model);

        markdown.Should().Contain("|finding-a|First Second|Critical|Materialized|Trace A/B|");
        markdown.Should().Contain("- finding-a: Evidence confirmed");
    }

    [Fact]
    public void Render_emits_schema_version_1_json_when_verification_provenance_is_bound()
    {
        Guid sourceSnapshot = Guid.NewGuid();
        FindingVerificationProvenance record = new(
            VerificationSubjectKind.Finding,
            "finding-a",
            VerificationMethodKind.SelfCheck,
            VerificationIndependenceKind.SameGenerator,
            VerificationEvidenceOutcome.Supported,
            "generator-v1",
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            sourceSnapshot,
            Guid.NewGuid(),
            null,
            Guid.NewGuid(),
            DateTime.UnixEpoch,
            24,
            null,
            null,
            "Fixture only.");

        FindingVerificationReportDocumentModel model = new()
        {
            ReportId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
            RunId = Guid.Parse("22222222-2222-2222-2222-222222222222"),
            SourceManifestHash = "sha256-sealed",
            ReportHash = "sha256-report",
            CreatedUtc = DateTime.UnixEpoch,
            Summary = new FindingVerificationReportConfirmedRateSummary { TotalResults = 1 },
            Findings =
            [
                new FindingVerificationReportFindingRow
                {
                    FindingId = "finding-a",
                    Status = "Not verifiable",
                    TraceText = "Trace",
                    VerificationProvenance = [record],
                    IndependentVerification = "Self-check (not independent) (generator-v1).",
                },
            ],
        };

        string markdown = FindingVerificationReportMarkdownRenderer.Render(model);

        markdown.Should().Contain("## Machine-readable verification provenance (schema version 1)");
        markdown.Should().Contain("```json");
        markdown.Should().Contain("\"schemaVersion\": 1");
        markdown.Should().Contain("\"findingId\": \"finding-a\"");
        markdown.Should().Contain("\"subjectId\": \"finding-a\"");
    }
}

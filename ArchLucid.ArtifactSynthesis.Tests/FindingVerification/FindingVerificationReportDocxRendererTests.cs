using ArchLucid.ArtifactSynthesis.FindingVerification;
using ArchLucid.ArtifactSynthesis.FindingVerification.Models;
using ArchLucid.Core.Findings;

using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Validation;
using DocumentFormat.OpenXml.Wordprocessing;

using FluentAssertions;

namespace ArchLucid.ArtifactSynthesis.Tests.FindingVerification;

[Trait("Category", "Unit")]
public sealed class FindingVerificationReportDocxRendererTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Render_strips_control_chars_from_finding_table_cells(bool usePackage)
    {
        const string titleWithControlChar = "Public\u0001 storage";

        FindingVerificationReportDocumentModel model = CreateModel(
            new FindingVerificationReportFindingRow
            {
                FindingId = "finding-a",
                Title = titleWithControlChar,
                Severity = "Critical",
                Status = "Materialized",
                TraceText = "RV-003 matched",
            });

        byte[] docx = Render(model, usePackage);

        using MemoryStream stream = new(docx);
        using WordprocessingDocument document = WordprocessingDocument.Open(stream, false);
        string xml = document.MainDocumentPart!.Document.OuterXml;

        xml.Should().Contain("Public storage");
        xml.Should().NotContain("\u0001");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Render_strips_control_chars_from_package_reference_hash_fields(bool usePackage)
    {
        FindingVerificationReportDocumentModel model = CreateModel(
            new FindingVerificationReportFindingRow
            {
                FindingId = "finding-a",
                Title = "Title",
                Severity = "Low",
                Status = "Materialized",
                TraceText = "trace",
            },
            sourceManifestHash: "sha256-sealed\u0001hash",
            reportHash: "sha256-report\u0002hash");

        byte[] docx = Render(model, usePackage);

        using MemoryStream stream = new(docx);
        using WordprocessingDocument document = WordprocessingDocument.Open(stream, false);
        string xml = document.MainDocumentPart!.Document.OuterXml;

        xml.Should().Contain("sha256-sealedhash");
        xml.Should().Contain("sha256-reporthash");
        xml.Should().NotContain("\u0001");
        xml.Should().NotContain("\u0002");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Render_includes_severity_column_matching_markdown_export(bool usePackage)
    {
        FindingVerificationReportDocumentModel model = CreateModel(
            new FindingVerificationReportFindingRow
            {
                FindingId = "finding-a",
                Title = "Public storage",
                Severity = "Critical",
                Status = "Materialized",
                TraceText = "RV-003 matched",
            });

        byte[] docx = Render(model, usePackage);

        using MemoryStream stream = new(docx);
        using WordprocessingDocument document = WordprocessingDocument.Open(stream, false);
        Table table = document.MainDocumentPart!.Document.Descendants<Table>()
            .Single(t => t.Elements<TableRow>().First().Elements<TableCell>().First().InnerText == "Finding ID");
        TableRow[] rows = table.Elements<TableRow>().ToArray();
        rows.Should().HaveCount(2);
        rows[0].Elements<TableCell>().Select(cell => cell.InnerText).Should().Equal(
            "Finding ID", "Title", "Severity", "Status", "Trace");
        rows[1].Elements<TableCell>().Select(cell => cell.InnerText).Should().Equal(
            "finding-a", "Public storage", "Critical", "Materialized", "RV-003 matched");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Render_labels_blank_finding_cells_as_stored_empty_per_column(bool usePackage)
    {
        FindingVerificationReportDocumentModel model = CreateModel(
            new FindingVerificationReportFindingRow
            {
                FindingId = "finding-a",
                Title = "   ",
                Severity = "",
                Status = "Materialized",
                TraceText = "RV-003 matched",
            });

        byte[] docx = Render(model, usePackage);

        using MemoryStream stream = new(docx);
        using WordprocessingDocument document = WordprocessingDocument.Open(stream, false);
        string xml = document.MainDocumentPart!.Document.OuterXml;

        xml.Should().Contain("Title was stored empty.");
        xml.Should().Contain("Severity was stored empty.");
        xml.Should().NotContain("Value was not stored.");
    }

    [Fact]
    public void Package_renderer_matches_default_document_text_styles_and_table_rows()
    {
        FindingVerificationReportDocumentModel model = CreateModel(
            new FindingVerificationReportFindingRow
            {
                FindingId = "finding-a",
                Title = "Public & private <𐐷> storage",
                Severity = null,
                Status = "Not verifiable",
                TraceText = "Untrusted\r\ntrace\u0001",
                IndependentVerification = "Self-check (not independent)",
            },
            decisionGradeVerification: new()
            {
                EvidenceBasis = "No independent pass",
                VerificationPassExists = false,
                IndependentlyVerifiedCount = 0,
                TotalDecisionGradeFindings = 1,
                FindingLines = ["Finding could not be independently verified."],
            });

        using MemoryStream original = new(Render(model, usePackage: false));
        using MemoryStream alternate = new(Render(model, usePackage: true));
        using WordprocessingDocument expected = WordprocessingDocument.Open(original, false);
        using WordprocessingDocument actual = WordprocessingDocument.Open(alternate, false);
        Body expectedBody = expected.MainDocumentPart!.Document.Body!;
        Body actualBody = actual.MainDocumentPart!.Document.Body!;

        new OpenXmlValidator().Validate(actual).Should().BeEmpty();
        actualBody.ChildElements.Select(x => x.LocalName).Should().Equal(expectedBody.ChildElements.Select(x => x.LocalName));
        actualBody.Descendants<Paragraph>().Select(p => (p.ParagraphProperties?.ParagraphStyleId?.Val?.Value, p.InnerText))
            .Should().Equal(expectedBody.Descendants<Paragraph>()
                .Select(p => (p.ParagraphProperties?.ParagraphStyleId?.Val?.Value, p.InnerText)));
        actualBody.Descendants<TableRow>().Select(r => r.Elements<TableCell>().Count())
            .Should().Equal(expectedBody.Descendants<TableRow>().Select(r => r.Elements<TableCell>().Count()));
        actualBody.InnerText.Should().Contain("Public & private <𐐷> storage")
            .And.Contain("Self-check (not independent)")
            .And.Contain("Untrusted trace")
            .And.Contain("No independent pass")
            .And.NotContain("Independently verified:");
    }

    private static byte[] Render(FindingVerificationReportDocumentModel model, bool usePackage)
    {
        FindingVerificationReportExportService service = usePackage
            ? new(new PackageFindingVerificationReportDocxRenderer())
            : new();
        return service.RenderDocx(model);
    }

    private static FindingVerificationReportDocumentModel CreateModel(
        FindingVerificationReportFindingRow finding,
        string sourceManifestHash = "sha256-sealed",
        string reportHash = "sha256-report",
        DecisionGradeVerificationExportSection? decisionGradeVerification = null)
    {
        return new FindingVerificationReportDocumentModel
        {
            ReportId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
            RunId = Guid.Parse("22222222-2222-2222-2222-222222222222"),
            SourceManifestHash = sourceManifestHash,
            ReportHash = reportHash,
            CreatedUtc = new DateTime(2026, 9, 8, 12, 0, 0, DateTimeKind.Utc),
            Summary = new FindingVerificationReportConfirmedRateSummary
            {
                TotalResults = 1,
                MaterializedCount = 1,
                MitigatedCount = 0,
                NotObservedCount = 0,
                NotVerifiableCount = 0,
                VerifiableDenominator = 1,
                ConfirmedNumerator = 1,
                ConfirmedRate = 1.0,
            },
            Findings = [finding],
            DecisionGradeVerification = decisionGradeVerification,
        };
    }
}

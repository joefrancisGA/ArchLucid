using ArchLucid.ArtifactSynthesis.FindingVerification.Models;

namespace ArchLucid.ArtifactSynthesis.FindingVerification;

public sealed class FindingVerificationReportExportService : IFindingVerificationReportExportService
{
    private readonly IFindingVerificationReportDocxRenderer _docxRenderer;

    public FindingVerificationReportExportService()
        : this(new OpenXmlFindingVerificationReportDocxRenderer())
    {
    }

    public FindingVerificationReportExportService(IFindingVerificationReportDocxRenderer docxRenderer)
    {
        _docxRenderer = docxRenderer ?? throw new ArgumentNullException(nameof(docxRenderer));
    }

    public byte[] RenderMarkdown(FindingVerificationReportDocumentModel model)
    {
        string markdown = FindingVerificationReportMarkdownRenderer.Render(model);
        return System.Text.Encoding.UTF8.GetBytes(markdown);
    }

    public byte[] RenderDocx(FindingVerificationReportDocumentModel model) =>
        _docxRenderer.Render(model);
}

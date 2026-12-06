using ArchLucid.ArtifactSynthesis.Docx.Builders;
using ArchLucid.ArtifactSynthesis.FindingVerification.Models;

using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;

namespace ArchLucid.ArtifactSynthesis.FindingVerification;

public static class FindingVerificationReportDocxRenderer
{
    public static byte[] Render(FindingVerificationReportDocumentModel model)
    {
        ArgumentNullException.ThrowIfNull(model);

        using MemoryStream stream = new();

        using (WordprocessingDocument document =
               WordprocessingDocument.Create(stream, WordprocessingDocumentType.Document, true))
        {
            MainDocumentPart main = document.AddMainDocumentPart();
            main.Document = new Document();
            Body body = main.Document.AppendChild(new Body());

            FindingVerificationDocxContent.Write(new OpenXmlBody(body), model);
            main.Document.Save();
        }

        return stream.ToArray();
    }

    private sealed class OpenXmlBody(Body body) : IFindingVerificationDocxBody
    {
        public void AddHeading(string text, string styleId) => WordDocumentBuilder.AddHeading(body, text, styleId);

        public void AddBodyText(string text) => WordDocumentBuilder.AddBodyText(body, text);

        public void AddSpacer() => WordDocumentBuilder.AddSpacer(body);

        public void AddBulletList(IEnumerable<string> items) => WordDocumentBuilder.AddBulletList(body, items);

        public void AddSimpleTable(IEnumerable<(string, string)> rows) => WordDocumentBuilder.AddSimpleTable(body, rows);

        public void AddFiveColumnTable(
            (string, string, string, string, string) header,
            IReadOnlyList<(string, string, string, string, string)> rows) =>
            WordDocumentBuilder.AddFiveColumnTable(body, header, rows);
    }
}

using System.IO.Compression;
using System.Xml.Linq;

using ArchLucid.ArtifactSynthesis.Docx;
using ArchLucid.ArtifactSynthesis.FindingVerification.Models;
using ArchLucid.ArtifactSynthesis.Sanitization;

namespace ArchLucid.ArtifactSynthesis.FindingVerification;

/// <summary>Writes the bounded verification report format with .NET ZIP and XML APIs.</summary>
public sealed class PackageFindingVerificationReportDocxRenderer : IFindingVerificationReportDocxRenderer
{
    private static readonly XNamespace Word = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";
    private static readonly XNamespace Types = "http://schemas.openxmlformats.org/package/2006/content-types";
    private static readonly XNamespace Relationships = "http://schemas.openxmlformats.org/package/2006/relationships";

    public byte[] Render(FindingVerificationReportDocumentModel model)
    {
        ArgumentNullException.ThrowIfNull(model);

        XElement body = new(Word + "body");
        FindingVerificationDocxContent.Write(new PackageBody(body), model);

        using MemoryStream output = new();
        using (ZipArchive archive = new(output, ZipArchiveMode.Create, leaveOpen: true))
        {
            WritePart(archive, "[Content_Types].xml",
                new XElement(Types + "Types",
                    new XElement(Types + "Default",
                        new XAttribute("Extension", "rels"),
                        new XAttribute("ContentType", "application/vnd.openxmlformats-package.relationships+xml")),
                    new XElement(Types + "Override",
                        new XAttribute("PartName", "/word/document.xml"),
                        new XAttribute("ContentType", "application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml"))));
            WritePart(archive, "_rels/.rels",
                new XElement(Relationships + "Relationships",
                    new XElement(Relationships + "Relationship",
                        new XAttribute("Id", "rId1"),
                        new XAttribute("Type", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument"),
                        new XAttribute("Target", "word/document.xml"))));
            WritePart(archive, "word/document.xml",
                new XElement(Word + "document", new XAttribute(XNamespace.Xmlns + "w", Word.NamespaceName), body));
        }

        return output.ToArray();
    }

    private static void WritePart(ZipArchive archive, string path, XElement root)
    {
        using Stream stream = archive.CreateEntry(path, CompressionLevel.Optimal).Open();
        new XDocument(root).Save(stream, SaveOptions.DisableFormatting);
    }

    private sealed class PackageBody(XElement body) : IFindingVerificationDocxBody
    {
        public void AddHeading(string text, string styleId) => body.Add(Paragraph(text, styleId));

        public void AddBodyText(string text) => body.Add(Paragraph(text, DocxStyleIds.BodyText));

        public void AddSpacer() => body.Add(Paragraph(string.Empty));

        public void AddBulletList(IEnumerable<string> items)
        {
            foreach (string item in items)
            {
                AddBodyText("\u2022 " + NormalizeText(item));
            }
        }

        public void AddSimpleTable(IEnumerable<(string, string)> rows)
        {
            XElement[] rendered = rows.Select(row => Row(false, row.Item1, row.Item2)).ToArray();
            if (rendered.Length > 0)
            {
                body.Add(Table(2, rendered));
            }
        }

        public void AddFiveColumnTable(
            (string, string, string, string, string) header,
            IReadOnlyList<(string, string, string, string, string)> rows)
        {
            XElement table = Table(5, [Row(true, header.Item1, header.Item2, header.Item3, header.Item4, header.Item5)]);
            foreach ((string a, string b, string c, string d, string e) in rows)
            {
                table.Add(Row(false, a, b, c, d, e));
            }

            body.Add(table);
        }

        private static XElement Table(int columns, IEnumerable<XElement> rows) =>
            new(Word + "tbl",
                new XElement(Word + "tblPr",
                    new XElement(Word + "tblBorders",
                        Border("top", 8), Border("left", 8), Border("bottom", 8), Border("right", 8),
                        Border("insideH", 4), Border("insideV", 4))),
                new XElement(Word + "tblGrid", Enumerable.Range(0, columns).Select(_ => new XElement(Word + "gridCol"))),
                rows);

        private static XElement Border(string side, int size) =>
            new(Word + side, new XAttribute(Word + "val", "single"), new XAttribute(Word + "sz", size));

        private static XElement Row(bool isHeader, params string[] cells) =>
            new(Word + "tr", cells.Select(text => new XElement(Word + "tc",
                isHeader
                    ? new XElement(Word + "tcPr", new XElement(Word + "shd",
                        new XAttribute(Word + "val", "clear"),
                        new XAttribute(Word + "color", "auto"),
                        new XAttribute(Word + "fill", "D9D9D9")))
                    : null,
                Paragraph(text, isHeader ? DocxStyleIds.TableHeader : null, isHeader))));

        private static XElement Paragraph(string text, string? style = null, bool bold = false) =>
            new(Word + "p",
                style is null ? null : new XElement(Word + "pPr",
                    new XElement(Word + "pStyle", new XAttribute(Word + "val", style))),
                new XElement(Word + "r",
                    bold ? new XElement(Word + "rPr", new XElement(Word + "b")) : null,
                    new XElement(Word + "t", NormalizeText(text))));

        private static string NormalizeText(string text) =>
            LlmArtifactFreeTextSanitizer.Sanitize(text)
                .Replace("\r\n", " ", StringComparison.Ordinal)
                .Replace('\n', ' ')
                .Replace('\r', ' ');
    }
}

using ArchLucid.ArtifactSynthesis.Docx.Helpers;

using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Drawing.Wordprocessing;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Validation;
using DocumentFormat.OpenXml.Wordprocessing;

namespace ArchLucid.ArtifactSynthesis.Tests.Docx;

[Trait("Category", "Unit")]
public sealed class ImageHelperDrawingIdTests
{
    private static readonly byte[] Png = Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+/4fkAAAAASUVORK5CYII=");

    [Fact]
    public void AddPng_retains_existing_drawing_ids_and_allocates_unique_ids_across_the_document()
    {
        using MemoryStream bytes = new();
        using (WordprocessingDocument document = WordprocessingDocument.Create(bytes, WordprocessingDocumentType.Document))
        {
            MainDocumentPart main = document.AddMainDocumentPart();
            Body body = new();
            main.Document = new Document(body);
            ImageHelper.AddPngToBody(document, body, Png, "Template drawing");
            body.Descendants<DocProperties>().Single().Id = 7U;

            HeaderPart headerPart = main.AddNewPart<HeaderPart>();
            headerPart.Header = new Header();
            ImageHelper.AddPngToHeader(headerPart, Png, "Existing logo");
            headerPart.Header.Descendants<DocProperties>().Single().Id = 1U;

            ImageHelper.AddPngToBody(document, body, Png, "Diagram one");
            ImageHelper.AddPngToBody(document, body, Png, "Diagram two");
            ImageHelper.AddPngToHeader(headerPart, Png, "New logo");
            Assert.Equal(3, body.Descendants<DocProperties>().Count());
            Assert.Equal(2, headerPart.Header.Descendants<DocProperties>().Count());
            body.AppendChild(new SectionProperties(
                new HeaderReference { Type = HeaderFooterValues.Default, Id = main.GetIdOfPart(headerPart) }));
            main.Document.Save();
            headerPart.Header.Save();
        }

        bytes.Position = 0;
        using WordprocessingDocument reopened = WordprocessingDocument.Open(bytes, false);
        MainDocumentPart result = reopened.MainDocumentPart!;
        DocProperties[] drawings = result.Document.Descendants<DocProperties>()
            .Concat(result.HeaderParts.Single().Header.Descendants<DocProperties>())
            .ToArray();
        Assert.Equal(5, drawings.Length);
        Assert.Equal(7U, drawings.Single(p => p.Name?.Value == "Template drawing").Id!.Value);
        Assert.Equal(1U, drawings.Single(p => p.Name?.Value == "Existing logo").Id!.Value);
        Assert.Equal(drawings.Length, drawings.Select(p => p.Id!.Value).Distinct().Count());
        Assert.DoesNotContain(new OpenXmlValidator().Validate(reopened), e => e.Id == "Sem_UniqueAttributeValue");
    }
}

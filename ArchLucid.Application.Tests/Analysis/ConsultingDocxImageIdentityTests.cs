using ArchLucid.Application.Analysis;

using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Drawing;
using DocumentFormat.OpenXml.Drawing.Wordprocessing;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Validation;
using DocumentFormat.OpenXml.Wordprocessing;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Analysis;

[Trait("Category", "Unit")]
public sealed class ConsultingDocxImageIdentityTests
{
    [Fact]
    public void AddImageToBody_keeps_cover_and_diagram_drawings_distinct_after_reopen()
    {
        byte[] png = Convert.FromBase64String(
            "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+aD1sAAAAASUVORK5CYII=");
        using MemoryStream stream = new();
        using (WordprocessingDocument document = WordprocessingDocument.Create(stream, WordprocessingDocumentType.Document))
        {
            MainDocumentPart mainPart = document.AddMainDocumentPart();
            Body body = new();
            mainPart.Document = new Document(body);

            ConsultingDocxOpenXmlPrimitives.AddImageToBody(mainPart, body, png, "Review board logo", 2_200_000L, 700_000L);
            ConsultingDocxOpenXmlPrimitives.AddImageToBody(mainPart, body, png, "Architecture Overview Diagram", 6_200_000L, 3_600_000L);
        }

        stream.Position = 0;
        using WordprocessingDocument reopened = WordprocessingDocument.Open(stream, false);
        MainDocumentPart reopenedMainPart = reopened.MainDocumentPart!;
        Document bodyDocument = reopenedMainPart.Document;
        DocProperties[] drawings = bodyDocument.Descendants<DocProperties>().ToArray();

        drawings.Select(drawing => drawing.Name!.Value).Should().Equal("Review board logo", "Architecture Overview Diagram");
        drawings.Select(drawing => drawing.Id!.Value).Should().OnlyHaveUniqueItems().And.OnlyContain(id => id > 0);

        string[] imageRelationships = bodyDocument.Descendants<Blip>().Select(blip => blip.Embed!.Value!).ToArray();
        imageRelationships.Should().HaveCount(2).And.OnlyHaveUniqueItems();
        imageRelationships.Select(reopenedMainPart.GetPartById).Should().OnlyContain(part => part is ImagePart);
        new OpenXmlValidator().Validate(reopened).Should().BeEmpty();
    }
}

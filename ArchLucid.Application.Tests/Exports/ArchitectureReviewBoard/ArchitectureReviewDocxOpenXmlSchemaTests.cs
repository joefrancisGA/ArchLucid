using ArchLucid.Application.Exports.ArchitectureReviewBoard;

using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Validation;
using DocumentFormat.OpenXml.Wordprocessing;

namespace ArchLucid.Application.Tests.Exports.ArchitectureReviewBoard;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class ArchitectureReviewDocxOpenXmlSchemaTests
{
    [Fact]
    public void AddKeyValueTable_WritesSchemaValidTableWithMatchingColumnWidths()
    {
        using MemoryStream package = new();
        using (WordprocessingDocument document = WordprocessingDocument.Create(package, WordprocessingDocumentType.Document))
        {
            MainDocumentPart main = document.AddMainDocumentPart();
            Body body = new();
            main.Document = new Document(body);
            ArchitectureReviewDocxOpenXmlPrimitives.AddKeyValueTable(
                body,
                [("HTTP correlation ID", "sample & value"), ("Snapshot version", "1.2.3")]);
            main.Document.Save();
        }

        package.Position = 0;
        using WordprocessingDocument reopened = WordprocessingDocument.Open(package, false);
        Table table = Assert.Single(reopened.MainDocumentPart!.Document.Body!.Elements<Table>());
        AssertSchemaValid(table);

        TableGrid grid = Assert.IsType<TableGrid>(table.GetFirstChild<TableGrid>());
        Assert.Equal(new[] { "2800", "6200" }, grid.Elements<GridColumn>().Select(static column => column.Width?.Value));

        TableRow[] rows = table.Elements<TableRow>().ToArray();
        Assert.Collection(rows,
            static row => AssertCells(row, "HTTP correlation ID", "sample & value"),
            static row => AssertCells(row, "Snapshot version", "1.2.3"));
    }

    [Fact]
    public void AttachDefaultFooter_WritesSchemaValidFooterAndPreservesTraceText()
    {
        using MemoryStream package = new();
        using (WordprocessingDocument document = WordprocessingDocument.Create(package, WordprocessingDocumentType.Document))
        {
            MainDocumentPart main = document.AddMainDocumentPart();
            Body body = new(new Paragraph(new Run(new Text("Review board"))));
            main.Document = new Document(body);
            ArchitectureReviewDocxOpenXmlPrimitives.AttachDefaultFooter(main, body, "Run ID: abc");
            main.Document.Save();
        }

        package.Position = 0;
        using WordprocessingDocument reopened = WordprocessingDocument.Open(package, false);
        MainDocumentPart reopenedMain = reopened.MainDocumentPart!;
        FooterReference reference = Assert.Single(reopenedMain.Document.Body!.Descendants<FooterReference>());
        Assert.Equal(HeaderFooterValues.Default, reference.Type?.Value);
        FooterPart footerPart = Assert.IsType<FooterPart>(reopenedMain.GetPartById(reference.Id!.Value!));
        Footer footer = footerPart.Footer;
        AssertSchemaValid(footer);
        RunProperties properties = Assert.Single(footer.Descendants<RunProperties>());
        Assert.Equal("18", properties.GetFirstChild<FontSize>()?.Val?.Value);
        Assert.Equal("718096", properties.GetFirstChild<Color>()?.Val?.Value);
        Assert.Equal("Run ID: abc", footer.InnerText);
    }

    [Fact]
    public void AddStylesPart_WritesSchemaValidStylesAndPreservesBoldSelection()
    {
        using MemoryStream package = new();
        using (WordprocessingDocument document = WordprocessingDocument.Create(package, WordprocessingDocumentType.Document))
        {
            MainDocumentPart main = document.AddMainDocumentPart();
            main.Document = new Document(new Body(new Paragraph()));
            ArchitectureReviewDocxOpenXmlPrimitives.AddStylesPart(main);
            main.Document.Save();
        }

        package.Position = 0;
        using WordprocessingDocument reopened = WordprocessingDocument.Open(package, false);
        Styles styles = reopened.MainDocumentPart!.StyleDefinitionsPart!.Styles!;
        AssertSchemaValid(styles);
        Assert.Equal(
            new[] { "DocTitle", "SectionHeading" },
            styles.Elements<Style>()
                .Where(static style => style.StyleRunProperties?.GetFirstChild<Bold>() is not null)
                .Select(static style => style.StyleId?.Value));
    }

    private static void AssertSchemaValid(OpenXmlElement element)
    {
        string[] errors = new OpenXmlValidator().Validate(element).Select(static error => error.Description).ToArray();
        Assert.True(errors.Length == 0, string.Join(Environment.NewLine, errors));
    }

    private static void AssertCells(TableRow row, string key, string value)
    {
        Assert.Collection(row.Elements<TableCell>(),
            cell =>
            {
                Assert.Equal(key, cell.InnerText);
                Assert.Equal("2800", cell.TableCellProperties?.TableCellWidth?.Width?.Value);
            },
            cell =>
            {
                Assert.Equal(value, cell.InnerText);
                Assert.Equal("6200", cell.TableCellProperties?.TableCellWidth?.Width?.Value);
            });
    }
}

using ArchLucid.Application.Pilots;
using ArchLucid.Application.Rendering;

using QuestPDF.Fluent;
using QuestPDF.Helpers;

using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;

namespace ArchLucid.Application.Tests.Pilots;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class MarkdownPdfRendererTests
{
    [Fact]
    public void Render_keeps_escaped_pipes_inside_the_original_table_cell()
    {
        string label = FirstValueReportMarkdownFormatting.EscapeMarkdownTableCell("Review|Evidence");
        string markdown = $"""
            | Category | Status |
            | :--- | ---: |
            | {label} | Ready |
            | Approval | Pending |
            """;

        Word[] words = RenderWords(markdown);

        Word category = Assert.Single(words, w => w.Text == "Category");
        Word status = Assert.Single(words, w => w.Text == "Status");
        Word labelWord = Assert.Single(words, w => w.Text == "Review|Evidence");
        Word ready = Assert.Single(words, w => w.Text == "Ready");
        Word approval = Assert.Single(words, w => w.Text == "Approval");
        Word pending = Assert.Single(words, w => w.Text == "Pending");
        AssertCell(labelWord, category, ready, status);
        AssertCell(approval, category, pending, status);
    }

    [Fact]
    public void Render_ignores_excess_cells_without_shifting_the_following_row()
    {
        Word[] words = RenderWords("""
            | Category | Status |
            | --- | --- |
            | Review | Ready | UnmatchedCell |
            | Approval | Pending |
            """);

        Assert.DoesNotContain(words, w => w.Text == "UnmatchedCell");
        AssertCell(
            Assert.Single(words, w => w.Text == "Approval"),
            Assert.Single(words, w => w.Text == "Category"),
            Assert.Single(words, w => w.Text == "Pending"),
            Assert.Single(words, w => w.Text == "Status"));
    }

    [Fact]
    public void Render_preserves_pipe_prefixed_text_outside_a_recognized_table()
    {
        Word[] words = RenderWords("""
            Summary

            | UnpairedNote

            | Category | Status |
            | --- | --- |
            | Approval | Pending |
            """);

        Assert.Contains(words, w => w.Text == "UnpairedNote");
        Assert.Contains(words, w => w.Text == "Pending");
    }

    private static Word[] RenderWords(string markdown)
    {
        byte[] bytes = QuestPdfDocumentBytes.Generate(container =>
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(25);
                page.Content().Column(column => MarkdownPdfRenderer.Render(column, markdown));
            }));
        using PdfDocument document = PdfDocument.Open(bytes);
        return document.GetPage(1).GetWords().ToArray();
    }

    private static void AssertCell(Word left, Word leftHeader, Word right, Word rightHeader)
    {
        Assert.InRange(left.BoundingBox.Left - leftHeader.BoundingBox.Left, -1.0, 1.0);
        Assert.InRange(right.BoundingBox.Left - rightHeader.BoundingBox.Left, -1.0, 1.0);
        Assert.InRange(left.BoundingBox.Bottom - right.BoundingBox.Bottom, -1.0, 1.0);
    }
}

using ArchLucid.ArtifactSynthesis.Docx.Builders;

using DocumentFormat.OpenXml.Wordprocessing;

namespace ArchLucid.ArtifactSynthesis.Tests;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class WordDocumentBuilderParagraphBoundaryTests
{
    [Theory]
    [InlineData("\n\n")]
    [InlineData("\r\n\r\n")]
    [InlineData("\r\r")]
    [InlineData("\r\n\n")]
    [InlineData("\n\r\n")]
    public void Multiline_body_keeps_blank_line_separated_paragraphs(string separator)
    {
        Body body = new();

        WordDocumentBuilder.AddMultilineBodyText(body, $" First paragraph {separator} Second paragraph ");

        Assert.Equal(["First paragraph", "Second paragraph"], body.Elements<Paragraph>().Select(p => p.InnerText));
    }

    [Fact]
    public void Multiline_body_keeps_single_line_breaks_within_the_paragraph()
    {
        Body body = new();

        WordDocumentBuilder.AddMultilineBodyText(body, "Line one\r\nline two\rline three\nline four.");

        Assert.Equal("Line one line two line three line four.", Assert.Single(body.Elements<Paragraph>()).InnerText);
    }
}

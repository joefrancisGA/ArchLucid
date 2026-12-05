using ArchLucid.ArtifactSynthesis.Docx.Builders;

using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Wordprocessing;

using Xunit;

namespace ArchLucid.ArtifactSynthesis.Tests.Docx;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class WordDocumentBuilderTests
{
    [Theory]
    [InlineData("  flowchart TD\n  A-->B\n\n  C-->D")]
    [InlineData("  flowchart TD\r\n  A-->B\r\n\r\n  C-->D")]
    [InlineData("  flowchart TD\r  A-->B\r\r  C-->D")]
    [InlineData("  flowchart TD\r\n  A-->B\n\r  C-->D")]
    public void AddMonospaceSourceLines_preserves_lines_and_indentation(string source)
    {
        Body body = new();

        WordDocumentBuilder.AddMonospaceSourceLines(body, source);

        Paragraph[] paragraphs = body.Elements<Paragraph>().ToArray();
        Assert.Equal(new[] { "  flowchart TD", "  A-->B", string.Empty, "  C-->D" }, paragraphs.Select(p => p.InnerText));
        Assert.All(paragraphs, p => Assert.Equal(SpaceProcessingModeValues.Preserve, Assert.Single(p.Descendants<Text>()).Space!.Value));
    }
}

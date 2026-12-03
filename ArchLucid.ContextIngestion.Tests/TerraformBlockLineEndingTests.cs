using ArchLucid.ContextIngestion.Infrastructure;

namespace ArchLucid.ContextIngestion.Tests;

[Trait("Suite", "Core")]
public sealed class TerraformBlockLineEndingTests
{
    [Theory]
    [InlineData("\n")]
    [InlineData("\r\n")]
    public void Resource_body_uses_original_offsets_when_heredoc_and_comments_are_masked(string newline)
    {
        string firstBody = string.Join(newline,
            " {",
            "  note = <<EOT",
            "  resource \"example\" \"not_a_resource\"",
            "  EOT",
            "}",
            "");
        string secondBody = string.Join(newline, " {", "  name = \"second\"", "}");
        string text = $"# Before the first header{newline}resource \"example\" \"first\"{firstBody}"
            + $"resource \"example\" \"second\"{secondBody}";

        Assert.Collection(SimpleTerraformResourceBlockParser.ExtractBlocks(text),
            first =>
            {
                Assert.Equal("first", first.Name);
                Assert.Equal(firstBody, first.Body);
            },
            second =>
            {
                Assert.Equal("second", second.Name);
                Assert.Equal(secondBody, second.Body);
            });
    }

    [Theory]
    [InlineData("\n")]
    [InlineData("\r\n")]
    public void Module_body_and_local_source_are_preserved_across_line_endings(string newline)
    {
        string firstBody = string.Join(newline, " {", "  source = \"./first\"", "}", "");
        string secondBody = string.Join(newline, " {", "  source = \"./second\"", "}");
        string text = $"# Before the first module{newline}module \"first\"{firstBody}"
            + $"module \"second\"{secondBody}";

        Assert.Collection(SimpleTerraformResourceBlockParser.ExtractModuleBlocks(text),
            first =>
            {
                Assert.Equal("./first", first.Source);
                Assert.Equal(firstBody, first.Body);
            },
            second =>
            {
                Assert.Equal("./second", second.Source);
                Assert.Equal(secondBody, second.Body);
            });
    }
}

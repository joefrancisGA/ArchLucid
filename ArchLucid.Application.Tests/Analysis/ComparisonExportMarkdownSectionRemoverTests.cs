using ArchLucid.Application.Analysis;

namespace ArchLucid.Application.Tests.Analysis;

[Trait("Category", "Unit")]
public sealed class ComparisonExportMarkdownSectionRemoverTests
{
    [Fact]
    public void RemoveSection_does_not_treat_literal_heading_in_a_fenced_block_as_a_section()
    {
        const string markdown =
            """
            ## Notes
            ~~~~md
            ## Compare Quality Delta
            Example only.
            ~~~
            # Still code
            ~~~~
            ## Evidence
            Original evidence.
            """;

        Assert.Equal(markdown, ComparisonExportMarkdownSectionRemover.RemoveSection(markdown, "## Compare Quality Delta"));
    }

    [Fact]
    public void RemoveSection_does_not_end_at_a_heading_inside_the_removed_sections_fence()
    {
        const string markdown =
            """
            ## Scope
            Keep this.

            ## Compare Quality Delta
            ```markdown
            # Example, not an actual boundary.
            ```
            Discard this.

            ## Evidence
            Keep this too.
            """;
        const string expected =
            """
            ## Scope
            Keep this.

            ## Evidence
            Keep this too.
            """;

        Assert.Equal(expected, ComparisonExportMarkdownSectionRemover.RemoveSection(markdown, "## Compare Quality Delta"));
    }

    [Theory]
    [InlineData("- Example")]
    [InlineData("10. Example")]
    public void RemoveSection_preserves_literal_heading_in_a_list_nested_fence(string listItem)
    {
        const string heading = "## Compare Quality Delta";
        string markdown = $"{listItem}\n\n    ~~~markdown\n    {heading}\n    Keep the example.\n    ~~~\n\n## Evidence\nKeep this.";

        Assert.Equal(markdown, ComparisonExportMarkdownSectionRemover.RemoveSection(markdown, heading));
    }

    [Fact]
    public void RemoveSection_does_not_stop_at_a_list_nested_fence_inside_the_removed_section()
    {
        const string markdown =
            """
            ## Scope
            Keep this.

            ## Compare Quality Delta
            - Example:

                ~~~markdown
                # Literal heading, not an export boundary.
                ~~~

            Discard this.

            ## Evidence
            Keep this too.
            """;
        const string expected =
            """
            ## Scope
            Keep this.

            ## Evidence
            Keep this too.
            """;

        Assert.Equal(expected, ComparisonExportMarkdownSectionRemover.RemoveSection(markdown, "## Compare Quality Delta"));
    }

    [Fact]
    public void RemoveSection_finds_a_real_heading_after_a_list_nested_fence()
    {
        const string before = "- Example:\n\n    ~~~markdown\n    ## Compare Quality Delta\n    Keep this.\n    ~~~\n\n";
        const string after = "## Evidence\nKeep the evidence.";
        const string markdown = before + "## Compare Quality Delta\nDiscard this.\n\n" + after;

        Assert.Equal(before + after, ComparisonExportMarkdownSectionRemover.RemoveSection(markdown, "## Compare Quality Delta"));
    }

    [Fact]
    public void RemoveSection_removes_h3_children_but_keeps_next_report_section()
    {
        const string markdown =
            "## Scope\r\nKeep this.\r\n\r\n## Compare Quality Delta\r\nDiscard this.\r\n" +
            "\r\n### Resource changes\r\nDiscard the subsection too.\r\n\r\n## Evidence\r\nKeep this too.";
        const string expected = "## Scope\r\nKeep this.\r\n\r\n## Evidence\r\nKeep this too.";

        Assert.Equal(expected, ComparisonExportMarkdownSectionRemover.RemoveSection(markdown, "## Compare Quality Delta"));
    }

}

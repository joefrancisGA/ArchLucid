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
}

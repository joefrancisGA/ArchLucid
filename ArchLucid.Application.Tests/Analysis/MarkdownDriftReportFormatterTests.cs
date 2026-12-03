using ArchLucid.Application.Analysis;

namespace ArchLucid.Application.Tests.Analysis;

[Trait("Category", "Unit")]
public sealed class MarkdownDriftReportFormatterTests
{
    [Fact]
    public void FormatHtml_does_not_emit_Markdown_escape_characters()
    {
        MarkdownDriftReportFormatter formatter = new();

        string html = formatter.FormatHtml(CreateDrift("tier A | tier B & tier C"));

        Assert.Contains("<td>tier A | tier B &amp; tier C</td>", html, StringComparison.Ordinal);
    }

    [Fact]
    public void FormatMarkdown_still_escapes_pipe_delimiters()
    {
        MarkdownDriftReportFormatter formatter = new();

        string markdown = formatter.FormatMarkdown(CreateDrift("tier A | tier B"));

        Assert.Contains(@"tier A \| tier B", markdown, StringComparison.Ordinal);
    }

    [Fact]
    public void FormatHtml_keeps_the_missing_value_label()
    {
        MarkdownDriftReportFormatter formatter = new();

        string html = formatter.FormatHtml(CreateDrift(null));

        Assert.Contains("<td>Value was not stored.</td>", html, StringComparison.Ordinal);
    }

    private static DriftAnalysisResult CreateDrift(string? storedValue) => new()
    {
        DriftDetected = true,
        Items = [new DriftItem { Category = "ValueChange", Path = "$.tiers", StoredValue = storedValue, RegeneratedValue = "tier D", Description = "Value changed" }],
    };
}

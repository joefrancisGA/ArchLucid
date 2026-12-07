using ArchLucid.Contracts.ProductLearning;
using ArchLucid.Persistence.Coordination.ProductLearning;

namespace ArchLucid.Persistence.Tests.ProductLearning;

[Trait("Category", "Unit")]
public sealed class ProductLearningTriageMarkdownLineBreakTests
{
    [Fact]
    public void Problem_area_stays_in_one_numbered_item()
    {
        var doc = new ProductLearningTriageReportDocument
        {
            TopProblemAreas = ["Diagram labels\r\nNeed more contrast", "Review drafts"]
        };

        string markdown = ProductLearningTriageReportMarkdownFormatter.Format(doc);

        Assert.Contains("1. Diagram labels Need more contrast" + Environment.NewLine
            + "2. Review drafts", markdown, StringComparison.Ordinal);
    }

    [Fact]
    public void Improvement_fields_stay_in_one_numbered_item()
    {
        var doc = new ProductLearningTriageReportDocument
        {
            TopImprovements =
            [
                new()
                {
                    Title = "Review\nlabels",
                    Severity = "Medium",
                    Area = "Architecture\nworkspace",
                    Summary = "Add contrast\r\nKeep existing labels"
                }
            ]
        };

        string markdown = ProductLearningTriageReportMarkdownFormatter.Format(doc);

        Assert.Contains("1. **Review labels** (Medium) — Architecture workspace: Add contrast Keep existing labels",
            markdown, StringComparison.Ordinal);
    }

    [Fact]
    public void Bare_carriage_return_does_not_split_a_table_row()
    {
        var doc = new ProductLearningTriageReportDocument
        {
            TriageQueuePreview =
            [
                new()
                {
                    Rank = 1,
                    Title = "Review | compare",
                    Severity = "Low",
                    DetailSummary = "First sentence\rSecond sentence"
                }
            ]
        };

        string markdown = ProductLearningTriageReportMarkdownFormatter.Format(doc);

        Assert.Contains("| 1 | Review · compare | Low | First sentence Second sentence | — |",
            markdown, StringComparison.Ordinal);
    }

    [Fact]
    public void Plain_document_preserves_heading_order_and_empty_states()
    {
        var doc = new ProductLearningTriageReportDocument { TopProblemAreas = ["Clean label"] };

        string markdown = ProductLearningTriageReportMarkdownFormatter.Format(doc);

        Assert.Contains("1. Clean label" + Environment.NewLine, markdown, StringComparison.Ordinal);
        Assert.Contains("## Triage queue (next to review)", markdown, StringComparison.Ordinal);
        Assert.Contains("*Queue empty for this scope and window.*", markdown, StringComparison.Ordinal);
    }
}

using Xunit;

namespace ArchLucid.Integrations.GitHub.Tests;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class GitHubAuthorityRunSummaryMarkdownTests
{
    [Fact]
    public void Format_combines_case_and_padding_variants_into_one_severity_count()
    {
        string markdown = GitHubAuthorityRunSummaryMarkdown.Format(Guid.NewGuid(), Guid.NewGuid(),
        [
            new("a", "", "High"),
            new("b", "", " high "),
            new("c", "", "HIGH"),
            new("d", "", "Low"),
            new("e", "", null),
        ], operatorRunDeepLink: null);

        Assert.Contains("- **High:** 3", markdown);
        Assert.Contains("- **Low:** 1", markdown);
        Assert.Contains("- **unspecified:** 1", markdown);
        Assert.DoesNotContain("- **high:**", markdown);
        Assert.DoesNotContain("- **HIGH:**", markdown);
    }
}

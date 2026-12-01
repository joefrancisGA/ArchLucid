using ArchLucid.Contracts.Agents;
using ArchLucid.Contracts.Findings;

namespace ArchLucid.Api.Tests;

[Trait("Category", "Unit")]
public sealed class GoldenCohortCategoryOracleTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Missing_legacy_results_cannot_satisfy_the_locked_category_check(bool expectCategory)
    {
        SortedSet<string> expected = new(StringComparer.Ordinal);
        if (expectCategory)
            expected.Add("Compliance");

        (string actual, bool matches) = GoldenCohortSimulatorDriftTests.CompareLegacyCategories([], expected);

        Assert.False(matches);
        Assert.Contains("no legacy agent results", actual, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Compliance", true)]
    [InlineData("Topology", false)]
    public void Legacy_categories_must_match_the_locked_set_exactly(string category, bool expectedMatch)
    {
        SortedSet<string> expected = new(StringComparer.Ordinal) { "Compliance" };
        AgentResult result = new() { Findings = [new ArchitectureFinding { Category = category }] };

        (string actual, bool matches) = GoldenCohortSimulatorDriftTests.CompareLegacyCategories([result], expected);

        Assert.Equal(category, actual);
        Assert.Equal(expectedMatch, matches);
    }
}

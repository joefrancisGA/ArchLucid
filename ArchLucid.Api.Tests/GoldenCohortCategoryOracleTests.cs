using ArchLucid.Contracts.Agents;
using ArchLucid.Contracts.Findings;
using ArchLucid.Core.GoldenCorpus;

namespace ArchLucid.Api.Tests;

[Trait("Category", "Unit")]
public sealed class GoldenCohortCategoryOracleTests
{
    [Fact]
    public async Task Incomplete_category_evidence_removes_actuals_from_the_previous_report()
    {
        DirectoryInfo reportRoot = Directory.CreateTempSubdirectory("golden-cohort-drift-");

        try
        {
            GoldenCohortDriftRow row = new("gc-example", new string('A', 64), new string('B', 64), false,
                "Compliance", "Compliance", true);
            string actualsPath = Path.Combine(reportRoot.FullName, "golden-cohort-drift-actuals.json");
            await GoldenCohortSimulatorDriftTests.WriteDriftReportFilesAsync(reportRoot.FullName, "complete", [row], true);
            Assert.Contains(new string('b', 64), await File.ReadAllTextAsync(actualsPath), StringComparison.Ordinal);

            await GoldenCohortSimulatorDriftTests.WriteDriftReportFilesAsync(reportRoot.FullName, "incomplete", [row], false);
            Assert.False(File.Exists(actualsPath));
            Assert.Equal("incomplete", await File.ReadAllTextAsync(Path.Combine(reportRoot.FullName, "golden-cohort-drift-latest.md")));
        }
        finally
        {
            reportRoot.Delete(recursive: true);
        }
    }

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

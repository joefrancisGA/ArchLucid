using ArchLucid.Contracts.ProductLearning;
using ArchLucid.Persistence.Coordination.ProductLearning;

namespace ArchLucid.Persistence.Tests.ProductLearning;

[Trait("Category", "Unit")]
public sealed class ProductLearningDisplayTruncationTests
{
    [Fact]
    public void Opportunity_title_does_not_split_a_supplementary_character()
    {
        string prefix = new('a', 119);
        FeedbackAggregate aggregate = new() { PatternKey = prefix + "🛠tail" };

        ImprovementOpportunity result = ProductLearningOpportunityScoring.MapAggregateToOpportunity(aggregate, 1, 1);

        Assert.Equal("Feedback pattern: " + prefix, result.Title);
    }

    [Fact]
    public void Sql_rollup_hint_does_not_split_a_supplementary_character()
    {
        string prefix = new('a', 239);
        FeedbackAggregateSqlRow row = new() { DominantThemeHint = prefix + "🛠tail" };

        FeedbackAggregate result = ProductLearningPilotSignalRepositoryCore.ToFeedbackAggregate(row);

        Assert.Equal(prefix, result.DominantThemeHint);
    }

    [Fact]
    public void Triage_summary_reserves_space_for_the_ellipsis_without_splitting_a_character()
    {
        string prefix = new('a', 38);
        LearningDashboardSummary summary = new()
        {
            Opportunities = [new ImprovementOpportunity { Summary = prefix + "🛠tail" }]
        };

        ProductLearningTriageReportDocument report = ProductLearningTriageReportBuilder.Build(
            summary,
            new ProductLearningTriageReportLimits { MaxSummaryChars = 40 },
            sinceUtc: null);

        Assert.Equal(prefix + "…", Assert.Single(report.TopImprovements).Summary);
    }

    [Fact]
    public void Complete_character_fitting_exactly_at_the_limit_is_preserved()
    {
        Assert.Equal("a🛠", ProductLearningPilotSignalRepositoryCore.TruncateForDisplay("a🛠tail", 3));
    }
}

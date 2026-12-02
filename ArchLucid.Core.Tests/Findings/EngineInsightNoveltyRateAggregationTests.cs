using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Findings;

using FluentAssertions;

using Xunit;

namespace ArchLucid.Core.Tests.Findings;

[Trait("Category", "Unit")]
public sealed class EngineInsightNoveltyRateAggregationTests
{
    [Fact]
    public void BuildRows_counts_each_finding_once_per_run_and_engine()
    {
        Guid firstRun = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        Guid secondRun = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");

        IReadOnlyList<EngineInsightNoveltyRateRow> rows = EngineInsightNoveltyRateAggregation.BuildRows(
            [
                new(firstRun, "f-1", "baseline"),
                new(firstRun, "f-1", "BASELINE"),
                new(firstRun, "f-2", "baseline"),
                new(secondRun, "f-1", "baseline"),
                new(firstRun, "f-1", "requirements"),
            ],
            [
                new(firstRun, "f-1"),
                new(firstRun, "f-1"),
            ]);

        EngineInsightNoveltyRateRow baseline = Assert.Single(rows, row => row.EngineType == "baseline");
        Assert.Equal(3, baseline.DecisionGradeCount);
        Assert.Equal(1, baseline.DidNotThinkOfThatCount);
        Assert.Equal(0.3333, baseline.Rate);

        EngineInsightNoveltyRateRow requirements = Assert.Single(rows, row => row.EngineType == "requirements");
        Assert.Equal(1, requirements.DecisionGradeCount);
        Assert.Equal(1, requirements.DidNotThinkOfThatCount);
        Assert.Equal(1.0, requirements.Rate);
    }

    [Fact]
    public void BuildRows_computes_rate_per_engine_type()
    {
        Guid runId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        List<EngineInsightNoveltyRateAggregation.DecisionGradeEmission> emissions =
        [
            new(runId, "f-1", "security-baseline"),
            new(runId, "f-2", "security-baseline"),
            new(runId, "f-3", "requirement"),
        ];
        List<EngineInsightNoveltyRateAggregation.NoveltySignalRef> signals =
        [
            new(runId, "f-1"),
        ];

        IReadOnlyList<EngineInsightNoveltyRateRow> rows =
            EngineInsightNoveltyRateAggregation.BuildRows(emissions, signals);

        rows.Should().HaveCount(2);
        rows.Should().Contain(row =>
            row.EngineType == "requirement"
            && row.DecisionGradeCount == 1
            && row.DidNotThinkOfThatCount == 0
            && row.Rate == 0);
        rows.Should().Contain(row =>
            row.EngineType == "security-baseline"
            && row.DecisionGradeCount == 2
            && row.DidNotThinkOfThatCount == 1
            && row.Rate == 0.5);
    }
}

using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Findings;
using ArchLucid.Decisioning.Findings;

using FluentAssertions;

namespace ArchLucid.Decisioning.Tests.Findings;

[Trait("Category", "Unit")]
public sealed class InsightDensityGateHumanCalibrationCalculatorTests
{
    [Fact]
    public void Calculate_requires_five_decision_grade_findings_to_report_novelty()
    {
        const string engine = "example-engine";
        FindingsSnapshot snapshot = new()
        {
            Findings = Enumerable.Range(1, 5).Select(i => new Finding
            {
                FindingId = $"f-{i}",
                EngineType = engine,
                Title = $"Observation {i}",
                Classification = i == 5
                    ? FindingClassification.ChecklistCoverage
                    : FindingClassification.DecisionGradeFinding,
            }).ToList(),
        };
        InsightDensityGateOptions options = new();
        IInsightDensityGate gate = new DeterministicInsightDensityGate(Microsoft.Extensions.Options.Options.Create(options));
        EngineInsightNoveltyRateRow[] observed =
        [
            new() { EngineType = engine, DecisionGradeCount = 5, DidNotThinkOfThatCount = 2, Rate = 0.4 },
        ];

        InsightDensityGateHumanCalibrationRow belowFloor =
            InsightDensityGateHumanCalibrationCalculator.Calculate(snapshot, gate, options, observed).Single();

        belowFloor.FindingCount.Should().Be(5);
        belowFloor.DecisionGradeCount.Should().Be(4);
        belowFloor.NoveltyRate.Should().BeNull();
        belowFloor.Residual.Should().BeNull();

        snapshot.Findings[4].Classification = FindingClassification.DecisionGradeFinding;
        InsightDensityGateHumanCalibrationRow atFloor =
            InsightDensityGateHumanCalibrationCalculator.Calculate(snapshot, gate, options, observed).Single();

        atFloor.DecisionGradeCount.Should().Be(5);
        atFloor.NoveltyRate.Should().Be(0.4);
    }

    [Fact]
    public void ApplyResiduals_leaves_residual_null_when_novelty_was_not_measured()
    {
        List<InsightDensityGateHumanCalibrationRow> rows =
        [
            new()
            {
                EngineType = "identity-blast-radius",
                FindingCount = 4,
                DecisionGradeCount = 4,
                MedianScore = 80,
                DidNotThinkOfThatCount = 4,
                NoveltyRate = null,
            },
        ];

        InsightDensityGateHumanCalibrationCalculator.ApplyResiduals(rows);

        rows[0].Residual.Should().BeNull();
    }

    [Fact]
    public void ApplyResiduals_ranks_high_novelty_low_score_engine_above_over_scored_engine()
    {
        List<InsightDensityGateHumanCalibrationRow> rows =
        [
            new()
            {
                EngineType = "identity-blast-radius",
                FindingCount = 10,
                DecisionGradeCount = 10,
                MedianScore = 60,
                NoveltyRate = 0.8,
            },
            new()
            {
                EngineType = "topology-coverage",
                FindingCount = 10,
                DecisionGradeCount = 10,
                MedianScore = 85,
                NoveltyRate = 0.1,
            },
        ];

        InsightDensityGateHumanCalibrationCalculator.ApplyResiduals(rows);

        InsightDensityGateHumanCalibrationRow identity = rows.Single(row => row.EngineType == "identity-blast-radius");
        InsightDensityGateHumanCalibrationRow coverage = rows.Single(row => row.EngineType == "topology-coverage");

        identity.Residual.Should().BeGreaterThan(coverage.Residual!.Value);
    }

    [Theory]
    [InlineData(true, -0.25, 0.25)]
    [InlineData(false, 0.25, -0.25)]
    public void ApplyResiduals_uses_midrank_for_equal_values(
        bool tieScores,
        double expectedFirstResidual,
        double expectedSecondResidual)
    {
        InsightDensityGateHumanCalibrationRow first = new()
        {
            EngineType = "engine-a", FindingCount = 5, MedianScore = 60, NoveltyRate = 0.2,
        };
        InsightDensityGateHumanCalibrationRow second = new()
        {
            EngineType = "engine-b",
            FindingCount = 5,
            MedianScore = tieScores ? 60 : 70,
            NoveltyRate = tieScores ? 0.4 : 0.2,
        };
        InsightDensityGateHumanCalibrationRow third = new()
        {
            EngineType = "engine-c", FindingCount = 5, MedianScore = 80, NoveltyRate = 0.8,
        };

        InsightDensityGateHumanCalibrationCalculator.ApplyResiduals([first, second, third]);

        first.Residual.Should().Be(expectedFirstResidual);
        second.Residual.Should().Be(expectedSecondResidual);
        third.Residual.Should().Be(0);

        InsightDensityGateHumanCalibrationCalculator.ApplyResiduals([third, second, first]);

        first.Residual.Should().Be(expectedFirstResidual);
        second.Residual.Should().Be(expectedSecondResidual);
        third.Residual.Should().Be(0);
    }

    [Fact]
    public void TryBuildJudgeResidualMap_uses_shared_rank_for_equal_engine_medians()
    {
        List<Finding> candidates = new[] { "engine-a", "engine-b", "engine-c" }
            .SelectMany(engine => Enumerable.Range(0, 5).Select(_ => new Finding
            {
                EngineType = engine,
                Classification = FindingClassification.DecisionGradeFinding,
                InsightDensityScore = engine == "engine-c" ? 80 : 60,
            }))
            .ToList();
        List<EngineInsightNoveltyRateRow> noveltyRates =
        [
            new() { EngineType = "engine-a", DecisionGradeCount = 5, DidNotThinkOfThatCount = 3, Rate = 0.6 },
            new() { EngineType = "engine-b", DecisionGradeCount = 5, DidNotThinkOfThatCount = 4, Rate = 0.8 },
            new() { EngineType = "engine-c", DecisionGradeCount = 5, DidNotThinkOfThatCount = 1, Rate = 0.2 },
        ];

        IReadOnlyDictionary<string, double>? residuals =
            InsightDensityGateHumanCalibrationCalculator.TryBuildJudgeResidualMap(candidates, noveltyRates);

        residuals.Should().NotBeNull();
        residuals!["engine-a"].Should().Be(0.25);
        residuals["engine-b"].Should().Be(0.75);
        residuals["engine-c"].Should().Be(-1);
    }

    [Fact]
    public void TryBuildJudgeResidualMap_uses_both_middle_scores_for_even_samples()
    {
        int[] mixedScores = [0, 0, 0, 100, 100, 100];
        List<Finding> candidates =
        [
            .. mixedScores.Select(score => new Finding
            {
                EngineType = "mixed",
                Classification = FindingClassification.DecisionGradeFinding,
                InsightDensityScore = score,
            }),
            .. mixedScores.Select(_ => new Finding
            {
                EngineType = "steady",
                Classification = FindingClassification.DecisionGradeFinding,
                InsightDensityScore = 60,
            }),
        ];
        List<EngineInsightNoveltyRateRow> noveltyRates =
        [
            new() { EngineType = "mixed", DecisionGradeCount = 6, DidNotThinkOfThatCount = 3, Rate = 0.5 },
            new() { EngineType = "steady", DecisionGradeCount = 6, DidNotThinkOfThatCount = 3, Rate = 0.5 },
        ];

        IReadOnlyDictionary<string, double>? residuals =
            InsightDensityGateHumanCalibrationCalculator.TryBuildJudgeResidualMap(candidates, noveltyRates);

        residuals.Should().NotBeNull();
        residuals!["mixed"].Should().Be(0.5);
        residuals["steady"].Should().Be(-0.5);
    }

    [Fact]
    public void TryBuildJudgeResidualMap_returns_engine_residuals_for_judge_candidates()
    {
        List<Finding> candidates =
        [
            new()
            {
                EngineType = "identity-blast-radius",
                Classification = FindingClassification.DecisionGradeFinding,
                InsightDensityScore = 60,
            },
            new()
            {
                EngineType = "identity-blast-radius",
                Classification = FindingClassification.DecisionGradeFinding,
                InsightDensityScore = 62,
            },
            new()
            {
                EngineType = "identity-blast-radius",
                Classification = FindingClassification.DecisionGradeFinding,
                InsightDensityScore = 58,
            },
            new()
            {
                EngineType = "identity-blast-radius",
                Classification = FindingClassification.DecisionGradeFinding,
                InsightDensityScore = 61,
            },
            new()
            {
                EngineType = "identity-blast-radius",
                Classification = FindingClassification.DecisionGradeFinding,
                InsightDensityScore = 59,
            },
            new()
            {
                EngineType = "topology-coverage",
                Classification = FindingClassification.DecisionGradeFinding,
                InsightDensityScore = 85,
            },
            new()
            {
                EngineType = "topology-coverage",
                Classification = FindingClassification.DecisionGradeFinding,
                InsightDensityScore = 84,
            },
            new()
            {
                EngineType = "topology-coverage",
                Classification = FindingClassification.DecisionGradeFinding,
                InsightDensityScore = 86,
            },
            new()
            {
                EngineType = "topology-coverage",
                Classification = FindingClassification.DecisionGradeFinding,
                InsightDensityScore = 83,
            },
            new()
            {
                EngineType = "topology-coverage",
                Classification = FindingClassification.DecisionGradeFinding,
                InsightDensityScore = 87,
            },
        ];

        List<EngineInsightNoveltyRateRow> noveltyRates =
        [
            new()
            {
                EngineType = "identity-blast-radius",
                DecisionGradeCount = 10,
                DidNotThinkOfThatCount = 8,
                Rate = 0.8,
            },
            new()
            {
                EngineType = "topology-coverage",
                DecisionGradeCount = 10,
                DidNotThinkOfThatCount = 1,
                Rate = 0.1,
            },
        ];

        IReadOnlyDictionary<string, double>? residuals =
            InsightDensityGateHumanCalibrationCalculator.TryBuildJudgeResidualMap(candidates, noveltyRates);

        residuals.Should().NotBeNull();
        residuals!["identity-blast-radius"].Should().BeGreaterThan(residuals["topology-coverage"]);
    }
}

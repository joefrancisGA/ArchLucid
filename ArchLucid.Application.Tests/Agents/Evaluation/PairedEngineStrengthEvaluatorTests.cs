using ArchLucid.Application.Agents.Evaluation;
using ArchLucid.Contracts.Agents.Evaluation;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Agents.Evaluation;

[Trait("Category", "Unit")]
public sealed class PairedEngineStrengthEvaluatorTests
{
    [Fact]
    public void Evaluate_rejects_stronger_claim_below_minimum_cases()
    {
        PairedEngineStrengthReport report = PairedEngineStrengthEvaluator.Evaluate(
            "cohort-v1",
            minimumCasesRequired: 3,
            [
                new PairedEngineStrengthCaseResult
                {
                    ScenarioId = "s1",
                    AnalysisFamily = "topology",
                    Outcome = PairedEngineStrengthOutcome.Win,
                    CandidateEngineIdentity = "candidate",
                    BaselineEngineIdentity = "baseline",
                },
            ]);

        report.CandidateStrongerThanBaseline.Should().BeFalse();
        report.ConfidenceOrInconclusiveStatus.Should().Contain("Inconclusive");
    }

    [Theory]
    [InlineData(PairedEngineStrengthOutcome.Inconclusive, 5, false)]
    [InlineData(PairedEngineStrengthOutcome.Inconclusive, 4, true)]
    [InlineData((PairedEngineStrengthOutcome)42, 5, false)]
    public void Evaluate_counts_only_scored_pairs_toward_minimum(
        PairedEngineStrengthOutcome unscoredOutcome, int minimumCases, bool expectedStronger)
    {
        PairedEngineStrengthOutcome[] outcomes =
        [
            PairedEngineStrengthOutcome.Win,
            PairedEngineStrengthOutcome.Win,
            PairedEngineStrengthOutcome.Draw,
            PairedEngineStrengthOutcome.Draw,
            unscoredOutcome,
            unscoredOutcome,
        ];
        PairedEngineStrengthCaseResult[] cases = outcomes.Select((outcome, i) => new PairedEngineStrengthCaseResult
        {
            ScenarioId = $"s{i}",
            AnalysisFamily = "topology",
            Outcome = outcome,
            CandidateEngineIdentity = "candidate",
            BaselineEngineIdentity = "baseline",
        }).ToArray();

        PairedEngineStrengthReport report = PairedEngineStrengthEvaluator.Evaluate("cohort-v1", minimumCases, cases);

        report.CaseCount.Should().Be(6);
        report.Cases.Should().Equal(cases);
        report.CandidateStrongerThanBaseline.Should().Be(expectedStronger);
        report.ConfidenceOrInconclusiveStatus.Should().Contain(expectedStronger
            ? "Candidate ahead"
            : $"fewer than {minimumCases} scored cases");
    }

    [Theory]
    [InlineData("baseline", true)]
    [InlineData("candidate", false)]
    public void Evaluate_requires_independent_engines_even_when_all_cases_are_wins(
        string firstBaselineIdentity, bool expectedStronger)
    {
        PairedEngineStrengthReport report = PairedEngineStrengthEvaluator.Evaluate(
            "cohort-v1",
            minimumCasesRequired: 2,
            [
                new PairedEngineStrengthCaseResult
                {
                    ScenarioId = "s1",
                    AnalysisFamily = "topology",
                    Outcome = PairedEngineStrengthOutcome.Win,
                    CandidateEngineIdentity = "candidate",
                    BaselineEngineIdentity = firstBaselineIdentity,
                },
                new PairedEngineStrengthCaseResult
                {
                    ScenarioId = "s2",
                    AnalysisFamily = "topology",
                    Outcome = PairedEngineStrengthOutcome.Win,
                    CandidateEngineIdentity = "candidate",
                    BaselineEngineIdentity = "baseline",
                },
            ]);

        report.CaseCount.Should().Be(2);
        report.CandidateStrongerThanBaseline.Should().Be(expectedStronger);
        report.ConfidenceOrInconclusiveStatus.Should().Contain(
            expectedStronger ? "Candidate ahead" : "same-engine judge");
    }

    [Theory]
    [InlineData(null, "baseline", "both engine identities")]
    [InlineData("", "baseline", "both engine identities")]
    [InlineData("candidate", "  ", "both engine identities")]
    [InlineData(" candidate ", "candidate", "same-engine")]
    public void Evaluate_does_not_claim_independent_engine_strength_when_identity_is_unverified(
        string? candidateIdentity, string? baselineIdentity, string expectedReason)
    {
        PairedEngineStrengthCaseResult[] cases =
        [
            new()
            {
                ScenarioId = "s1",
                AnalysisFamily = "topology",
                Outcome = PairedEngineStrengthOutcome.Win,
                CandidateEngineIdentity = "candidate",
                BaselineEngineIdentity = "baseline",
            },
            new()
            {
                ScenarioId = "s2",
                AnalysisFamily = "topology",
                Outcome = PairedEngineStrengthOutcome.Win,
                CandidateEngineIdentity = candidateIdentity!,
                BaselineEngineIdentity = baselineIdentity!,
            },
        ];

        PairedEngineStrengthReport report = PairedEngineStrengthEvaluator.Evaluate("cohort-v1", 2, cases);

        Assert.False(report.CandidateStrongerThanBaseline);
        Assert.StartsWith("Inconclusive:", report.ConfidenceOrInconclusiveStatus);
        Assert.Contains(expectedReason, report.ConfidenceOrInconclusiveStatus);
        report.Cases.Should().Equal(cases);
    }

}
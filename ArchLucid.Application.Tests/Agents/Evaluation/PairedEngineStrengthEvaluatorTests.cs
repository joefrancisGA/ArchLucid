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
}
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
}
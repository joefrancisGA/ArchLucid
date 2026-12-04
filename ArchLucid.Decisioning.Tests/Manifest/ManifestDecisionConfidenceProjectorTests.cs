using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Manifest;
using ArchLucid.Decisioning.Manifest;

using FluentAssertions;

namespace ArchLucid.Decisioning.Tests.Manifest;

[Trait("Category", "Unit")]
public sealed class ManifestDecisionConfidenceProjectorTests
{
    [Fact]
    public void FromFinding_prefers_evaluation_score()
    {
        Finding finding = new()
        {
            FindingId = "f1",
            EvaluationConfidenceScore = 82,
            ConfidenceScore = 0.5,
        };

        (double? confidence, DecisionConfidenceSource source) = ManifestDecisionConfidenceProjector.FromFinding(finding);

        confidence.Should().Be(82);
        source.Should().Be(DecisionConfidenceSource.FindingEvaluation);
    }

    [Fact]
    public void FromFinding_uses_aggregate_when_evaluation_missing()
    {
        Finding finding = new() { FindingId = "f2", ConfidenceScore = 0.71 };

        (double? confidence, DecisionConfidenceSource source) = ManifestDecisionConfidenceProjector.FromFinding(finding);

        confidence.Should().Be(0.71);
        source.Should().Be(DecisionConfidenceSource.FindingAggregate);
    }

    [Fact]
    public void ApplyTo_clears_prior_decision_confidence_and_source_when_finding_has_no_score()
    {
        ResolvedArchitectureDecision decision = new()
        {
            DecisionId = "d-1",
            Confidence = 82,
            ConfidenceSource = DecisionConfidenceSource.FindingEvaluation,
        };

        ManifestDecisionConfidenceProjector.ApplyTo(decision, new Finding { FindingId = "f-1" });

        decision.Confidence.Should().BeNull();
        decision.ConfidenceSource.Should().Be(DecisionConfidenceSource.Unknown);
        decision.DecisionId.Should().Be("d-1");
    }

    [Fact]
    public void FromFinding_null_scores_yield_Unknown_not_zero()
    {
        Finding finding = new() { FindingId = "f3" };

        (double? confidence, DecisionConfidenceSource source) = ManifestDecisionConfidenceProjector.FromFinding(finding);

        confidence.Should().BeNull();
        source.Should().Be(DecisionConfidenceSource.Unknown);
    }
}

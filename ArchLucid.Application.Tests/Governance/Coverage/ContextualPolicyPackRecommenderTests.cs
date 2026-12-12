using ArchLucid.Application.Governance.Coverage;
using ArchLucid.Contracts.Governance.Coverage;

namespace ArchLucid.Application.Tests.Governance.Coverage;

[Trait("Category", "Unit")]
public sealed class ContextualPolicyPackRecommenderTests
{
    [Theory]
    [InlineData("Phishing simulation for internal staff")]
    [InlineData("The component label is ABCDEFG")]
    [InlineData("Project code APIIdentifier")]
    public void Recommend_does_not_treat_embedded_acronyms_as_evidence(string description)
    {
        IReadOnlyList<ContextualPolicyPackRecommendation> result = ContextualPolicyPackRecommender.Recommend(
            new CoveragePreviewInput { DescriptionText = description });

        Assert.Empty(result);
        Assert.DoesNotContain(result, row => row.Confidence == RecommendationConfidence.High);
    }

    [Theory]
    [InlineData("LLM inference for logs", "intake.ai-workload")]
    [InlineData("LLMs in internal support", "intake.ai-workload")]
    [InlineData("PCI-DSS requirement", "intake.pci")]
    [InlineData("Ingests PHI/PII", "intake.phi-or-healthcare")]
    [InlineData("Stores health records", "intake.phi-or-healthcare")]
    public void Recommend_matches_acronyms_and_expanded_phrases(string description, string trigger)
    {
        IReadOnlyList<ContextualPolicyPackRecommendation> result = ContextualPolicyPackRecommender.Recommend(
            new CoveragePreviewInput { DescriptionText = description });

        ContextualPolicyPackRecommendation match = Assert.Single(
            result,
            row => row.TriggerKey == trigger && row.Confidence == RecommendationConfidence.High);
        Assert.False(string.IsNullOrWhiteSpace(match.Rationale));
    }
}

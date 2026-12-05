using ArchLucid.Application.InfraEvidence;
using ArchLucid.ArtifactSynthesis.Classifiers;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
public sealed class EventGridEvidenceCompletenessReviewTests
{
    [Theory]
    [InlineData("Enabled", "Succeeded", false, false, nameof(EventGridEvidenceCompletenessReview.Verdict.LocalAuthenticationNonCompliant))]
    [InlineData("Disabled", "Failed", false, false, nameof(EventGridEvidenceCompletenessReview.Verdict.CollectionIncomplete))]
    [InlineData("InsufficientEvidence", "Succeeded", false, false, nameof(EventGridEvidenceCompletenessReview.Verdict.InsufficientEvidence))]
    [InlineData("Disabled", "Succeeded", true, false, nameof(EventGridEvidenceCompletenessReview.Verdict.DestinationAuthenticationUnverified))]
    [InlineData("Disabled", "Succeeded", false, true, nameof(EventGridEvidenceCompletenessReview.Verdict.CollectionIncomplete))]
    [InlineData("Disabled", "Succeeded", false, false, nameof(EventGridEvidenceCompletenessReview.Verdict.SatisfiedForReviewedScope))]
    public void Evaluate_never_implies_compliance_from_missing_subscription_evidence(
        string localAuth,
        string collectionStatus,
        bool destinationUnverified,
        bool enumerationDenied,
        string expected)
    {
        AzureInventorySecurityBaselineClassifier.EventGridLocalAuthenticationPosture posture =
            Enum.Parse<AzureInventorySecurityBaselineClassifier.EventGridLocalAuthenticationPosture>(localAuth);

        Assert.Equal(expected, EventGridEvidenceCompletenessReview.Evaluate(
            posture, collectionStatus, destinationUnverified, enumerationDenied).ToString());
    }
}
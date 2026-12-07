using ArchLucid.ArtifactSynthesis.Classifiers;

namespace ArchLucid.Application.InfraEvidence;

/// <summary>FND-099: Defense-in-depth completeness for Event Grid posture signals. Never infers compliance from absence.</summary>
public static class EventGridEvidenceCompletenessReview
{
    public enum Verdict
    {
        InsufficientEvidence,
        CollectionIncomplete,
        LocalAuthenticationNonCompliant,
        DestinationAuthenticationUnverified,
        SatisfiedForReviewedScope,
    }

    public static Verdict Evaluate(
        AzureInventorySecurityBaselineClassifier.EventGridLocalAuthenticationPosture localAuthentication,
        string? subscriptionCollectionStatus,
        bool destinationAuthenticationUnverified,
        bool publisherEnumerationDenied)
    {
        if (publisherEnumerationDenied)
            return Verdict.CollectionIncomplete;

        if (string.IsNullOrWhiteSpace(subscriptionCollectionStatus)
            || !subscriptionCollectionStatus.Equals("Succeeded", StringComparison.OrdinalIgnoreCase))
            return Verdict.CollectionIncomplete;

        if (localAuthentication == AzureInventorySecurityBaselineClassifier.EventGridLocalAuthenticationPosture.InsufficientEvidence)
            return Verdict.InsufficientEvidence;

        if (localAuthentication == AzureInventorySecurityBaselineClassifier.EventGridLocalAuthenticationPosture.Enabled)
            return Verdict.LocalAuthenticationNonCompliant;

        if (destinationAuthenticationUnverified)
            return Verdict.DestinationAuthenticationUnverified;

        return Verdict.SatisfiedForReviewedScope;
    }
}
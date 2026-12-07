using ArchLucid.ArtifactSynthesis.Classifiers;

namespace ArchLucid.Application.InfraEvidence;

/// <summary>Per-resource inputs for <see cref="EventGridEvidenceCompletenessReview"/> (FND-099).</summary>
public sealed record EventGridEvidenceCompletenessInput(
    AzureInventorySecurityBaselineClassifier.EventGridLocalAuthenticationPosture LocalAuthentication,
    string? SubscriptionCollectionStatus,
    bool DestinationAuthenticationUnverified,
    bool PublisherEnumerationDenied);
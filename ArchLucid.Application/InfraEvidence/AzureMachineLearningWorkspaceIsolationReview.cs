using ArchLucid.ArtifactSynthesis.Classifiers;

namespace ArchLucid.Application.InfraEvidence;

/// <summary>FND-102: Advisory completeness for Azure ML workspace isolation signals. Never infers compliance from absence.</summary>
public static class AzureMachineLearningWorkspaceIsolationReview
{
    public enum Verdict
    {
        InsufficientEvidence,
        PublicNetworkNonCompliant,
        OutboundNotRestricted,
        SatisfiedForReviewedScope,
    }

    public static Verdict Evaluate(
        AzureInventorySecurityBaselineClassifier.MachineLearningWorkspaceIsolationPosture isolation,
        bool workspaceCollectionSucceeded)
    {
        if (!workspaceCollectionSucceeded)
            return Verdict.InsufficientEvidence;

        return isolation switch
        {
            AzureInventorySecurityBaselineClassifier.MachineLearningWorkspaceIsolationPosture.InsufficientEvidence
                => Verdict.InsufficientEvidence,
            AzureInventorySecurityBaselineClassifier.MachineLearningWorkspaceIsolationPosture.PublicNetworkEnabled
                => Verdict.PublicNetworkNonCompliant,
            AzureInventorySecurityBaselineClassifier.MachineLearningWorkspaceIsolationPosture.OutboundNotRestricted
                => Verdict.OutboundNotRestricted,
            AzureInventorySecurityBaselineClassifier.MachineLearningWorkspaceIsolationPosture.SatisfiedForReviewedScope
                => Verdict.SatisfiedForReviewedScope,
            _ => Verdict.InsufficientEvidence,
        };
    }
}
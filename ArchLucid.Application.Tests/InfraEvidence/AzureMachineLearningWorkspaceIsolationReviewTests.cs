using ArchLucid.Application.InfraEvidence;
using ArchLucid.ArtifactSynthesis.Classifiers;
using FluentAssertions;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class AzureMachineLearningWorkspaceIsolationReviewTests
{
    [Theory]
    [InlineData(AzureInventorySecurityBaselineClassifier.MachineLearningWorkspaceIsolationPosture.PublicNetworkEnabled,
        true, AzureMachineLearningWorkspaceIsolationReview.Verdict.PublicNetworkNonCompliant)]
    [InlineData(AzureInventorySecurityBaselineClassifier.MachineLearningWorkspaceIsolationPosture.OutboundNotRestricted,
        true, AzureMachineLearningWorkspaceIsolationReview.Verdict.OutboundNotRestricted)]
    [InlineData(AzureInventorySecurityBaselineClassifier.MachineLearningWorkspaceIsolationPosture.SatisfiedForReviewedScope,
        true, AzureMachineLearningWorkspaceIsolationReview.Verdict.SatisfiedForReviewedScope)]
    [InlineData(AzureInventorySecurityBaselineClassifier.MachineLearningWorkspaceIsolationPosture.InsufficientEvidence,
        false, AzureMachineLearningWorkspaceIsolationReview.Verdict.InsufficientEvidence)]
    public void Evaluate_maps_classifier_posture(
        AzureInventorySecurityBaselineClassifier.MachineLearningWorkspaceIsolationPosture isolation,
        bool collected,
        AzureMachineLearningWorkspaceIsolationReview.Verdict expected) =>
        AzureMachineLearningWorkspaceIsolationReview.Evaluate(isolation, collected).Should().Be(expected);
}
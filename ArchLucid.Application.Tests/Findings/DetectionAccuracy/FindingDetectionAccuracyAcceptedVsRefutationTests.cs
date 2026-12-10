using ArchLucid.Application.Findings.DetectionAccuracy;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Findings.DecisionGradeVerification;
using ArchLucid.Contracts.Findings.DetectionAccuracy;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Findings.DetectionAccuracy;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class FindingDetectionAccuracyAcceptedVsRefutationTests
{
  private const string SharedFindingId = "finding-shared-detector-output";

  [Fact]
  public void Accepted_risk_does_not_count_against_detection_accuracy_or_negative_tuning()
  {
    FindingDetectionAccuracyDispositionContext accepted = BaseContext with
    {
      LatestDisposition = FindingDisposition.Accepted,
    };

    FindingDetectionAccuracyOutcome outcome = FindingDetectionAccuracyOutcomeResolver.Resolve(accepted);

    outcome.Label.Should().Be(FindingDetectionAccuracyLabel.AcceptedRisk);
    outcome.CountsAgainstDetectionAccuracy.Should().BeFalse();
    outcome.IsNegativeTuningExample.Should().BeFalse();
  }

  [Fact]
  public void Evidence_backed_refutation_counts_against_detection_accuracy_and_becomes_negative_tuning()
  {
    FindingDetectionAccuracyDispositionContext refuted = BaseContext with
    {
      LatestDisposition = FindingDisposition.RejectedAsNotApplicable,
      FalsificationOutcome = FalsificationDisposition.Refuted,
    };

    FindingDetectionAccuracyOutcome outcome = FindingDetectionAccuracyOutcomeResolver.Resolve(refuted);

    outcome.Label.Should().Be(FindingDetectionAccuracyLabel.EvidenceBackedFalsePositive);
    outcome.CountsAgainstDetectionAccuracy.Should().BeTrue();
    outcome.IsNegativeTuningExample.Should().BeTrue();
  }

  [Fact]
  public void Rejected_without_refutation_signal_does_not_count_as_false_positive()
  {
    FindingDetectionAccuracyDispositionContext rejectedOnly = BaseContext with
    {
      LatestDisposition = FindingDisposition.RejectedAsNotApplicable,
    };

    FindingDetectionAccuracyOutcome outcome = FindingDetectionAccuracyOutcomeResolver.Resolve(rejectedOnly);

    outcome.Label.Should().Be(FindingDetectionAccuracyLabel.OperatorRejectedNotApplicable);
    outcome.CountsAgainstDetectionAccuracy.Should().BeFalse();
    outcome.IsNegativeTuningExample.Should().BeFalse();
  }

  [Fact]
  public void Accepted_disposition_wins_over_refutation_signal_on_same_finding_shape()
  {
    FindingDetectionAccuracyDispositionContext acceptedDespiteRefutation = BaseContext with
    {
      LatestDisposition = FindingDisposition.Accepted,
      FalsificationOutcome = FalsificationDisposition.Refuted,
    };

    FindingDetectionAccuracyOutcome outcome =
      FindingDetectionAccuracyOutcomeResolver.Resolve(acceptedDespiteRefutation);

    outcome.Label.Should().Be(FindingDetectionAccuracyLabel.AcceptedRisk);
    outcome.CountsAgainstDetectionAccuracy.Should().BeFalse();
    outcome.IsNegativeTuningExample.Should().BeFalse();
  }

  [Fact]
  public void Verification_not_observed_alone_is_evidence_backed_false_positive()
  {
    FindingDetectionAccuracyDispositionContext verificationRefuted = BaseContext with
    {
      VerificationStatus = FindingVerificationStatus.NotObserved,
    };

    FindingDetectionAccuracyOutcome outcome =
      FindingDetectionAccuracyOutcomeResolver.Resolve(verificationRefuted);

    outcome.Label.Should().Be(FindingDetectionAccuracyLabel.EvidenceBackedFalsePositive);
    outcome.CountsAgainstDetectionAccuracy.Should().BeTrue();
    outcome.IsNegativeTuningExample.Should().BeTrue();
  }

  private static FindingDetectionAccuracyDispositionContext BaseContext =>
    new()
    {
      FindingId = SharedFindingId,
      LatestDisposition = null,
      FalsificationOutcome = null,
      VerificationStatus = null,
    };
}
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Findings.DecisionGradeVerification;
using ArchLucid.Contracts.Findings.DetectionAccuracy;

namespace ArchLucid.Application.Findings.DetectionAccuracy;

/// <summary>
///     Maps stickiness disposition and verification/falsification signals to internal detection-accuracy labels.
///     Work-queue classification (<see cref="Runs.Finalization.FinalizeQualityFindingSignals" />) is unchanged.
/// </summary>
public static class FindingDetectionAccuracyOutcomeResolver
{
    public static FindingDetectionAccuracyOutcome Resolve(FindingDetectionAccuracyDispositionContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (context.LatestDisposition is FindingDisposition.Accepted)
        {
            return new FindingDetectionAccuracyOutcome
            {
                Label = FindingDetectionAccuracyLabel.AcceptedRisk,
                CountsAgainstDetectionAccuracy = false,
                IsNegativeTuningExample = false,
            };
        }

        if (HasEvidenceBackedRefutation(context))
        {
            return new FindingDetectionAccuracyOutcome
            {
                Label = FindingDetectionAccuracyLabel.EvidenceBackedFalsePositive,
                CountsAgainstDetectionAccuracy = true,
                IsNegativeTuningExample = true,
            };
        }

        if (context.LatestDisposition is FindingDisposition.RejectedAsNotApplicable)
        {
            return new FindingDetectionAccuracyOutcome
            {
                Label = FindingDetectionAccuracyLabel.OperatorRejectedNotApplicable,
                CountsAgainstDetectionAccuracy = false,
                IsNegativeTuningExample = false,
            };
        }

        return new FindingDetectionAccuracyOutcome
        {
            Label = FindingDetectionAccuracyLabel.Unset,
            CountsAgainstDetectionAccuracy = false,
            IsNegativeTuningExample = false,
        };
    }

    /// <summary>
    ///     Engineering signals until product defines a persisted "evidence-backed refutation" stickiness field.
    /// </summary>
    private static bool HasEvidenceBackedRefutation(FindingDetectionAccuracyDispositionContext context)
    {
        if (context.FalsificationOutcome is FalsificationDisposition.Refuted)
        {
            return true;
        }

        if (context.VerificationStatus is FindingVerificationStatus.NotObserved)
        {
            return true;
        }

        return false;
    }
}
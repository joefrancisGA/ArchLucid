using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Findings.DecisionGradeVerification;

namespace ArchLucid.Application.Findings.DetectionAccuracy;

/// <summary>
///     Inputs for internal detection-accuracy labeling. Triage workflow fields are intentionally omitted.
/// </summary>
public sealed record FindingDetectionAccuracyDispositionContext
{
    public string FindingId
    {
        get;
        init;
    } = string.Empty;

    public FindingDisposition? LatestDisposition
    {
        get;
        init;
    }

    public FalsificationDisposition? FalsificationOutcome
    {
        get;
        init;
    }

    public FindingVerificationStatus? VerificationStatus
    {
        get;
        init;
    }
}
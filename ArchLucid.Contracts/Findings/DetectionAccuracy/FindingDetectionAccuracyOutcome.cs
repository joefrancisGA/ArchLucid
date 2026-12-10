namespace ArchLucid.Contracts.Findings.DetectionAccuracy;

/// <summary>Detection-accuracy and tuning posture derived from disposition and verification inputs.</summary>
public sealed record FindingDetectionAccuracyOutcome
{
    public FindingDetectionAccuracyLabel Label
    {
        get;
        init;
    } = FindingDetectionAccuracyLabel.Unset;

    public bool CountsAgainstDetectionAccuracy
    {
        get;
        init;
    }

    public bool IsNegativeTuningExample
    {
        get;
        init;
    }
}
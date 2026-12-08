namespace ArchLucid.Core.InfraEvidence;

/// <summary>Bounded defaults for SecureNow posture trend evaluation in operator preview surfaces.</summary>
public static class SecureNowPostureEvaluationDefaults
{
    public static readonly TimeSpan LookbackWindow = TimeSpan.FromDays(90);
    public static readonly TimeSpan MaxObservationAge = TimeSpan.FromDays(45);
    public static readonly TimeSpan MinSustainedAboveBaselineSpan = TimeSpan.FromDays(7);
}
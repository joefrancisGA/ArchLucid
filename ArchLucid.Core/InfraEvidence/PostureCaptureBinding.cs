namespace ArchLucid.Core.InfraEvidence;

/// <summary>Receipt-bound capture and algorithm pins that participate in the posture projection digest.</summary>
public sealed record PostureCaptureBinding(
    string AlgorithmSetVersion,
    string SettingsSha256,
    string Configuration,
    string CaptureMethod,
    string CaptureVersion,
    string CollectorVersion,
    string CoverageModuleBuildId)
{
    public void DemandValid()
    {
        if (!PostureLedger.IsSha256(SettingsSha256) || !PostureLedger.IsSha256(AlgorithmSetVersion)
            || string.IsNullOrWhiteSpace(Configuration) || Configuration.Length > 256
            || string.IsNullOrWhiteSpace(CaptureMethod) || CaptureMethod.Length > 128
            || string.IsNullOrWhiteSpace(CaptureVersion) || CaptureVersion.Length > 128
            || string.IsNullOrWhiteSpace(CollectorVersion) || CollectorVersion.Length > 128
            || string.IsNullOrWhiteSpace(CoverageModuleBuildId) || CoverageModuleBuildId.Length > 128)
            throw new ArgumentException("The posture capture binding must pin bounded receipt versions.");
    }
}
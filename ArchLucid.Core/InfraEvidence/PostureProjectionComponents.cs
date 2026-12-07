namespace ArchLucid.Core.InfraEvidence;

/// <summary>Versioned comparison axes for paired posture observations. Changes are not observed deterioration.</summary>
public sealed record PostureProjectionComponents(
    string ScoreModelId,
    string ComparisonPolicyId,
    string ExposureIdentityId,
    string CriticalityMethodId,
    string CoverageSemanticsId)
{
    public void DemandValid()
    {
        if (string.IsNullOrWhiteSpace(ScoreModelId) || ScoreModelId.Length > 128
            || string.IsNullOrWhiteSpace(ComparisonPolicyId) || ComparisonPolicyId.Length > 128
            || string.IsNullOrWhiteSpace(ExposureIdentityId) || ExposureIdentityId.Length > 128
            || string.IsNullOrWhiteSpace(CriticalityMethodId) || CriticalityMethodId.Length > 128
            || string.IsNullOrWhiteSpace(CoverageSemanticsId) || CoverageSemanticsId.Length > 128)
            throw new ArgumentException("Each posture comparison axis must bind a bounded version id.");
    }
}
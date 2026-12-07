namespace ArchLucid.Core.InfraEvidence.Temporal;

/// <summary>Shared bounds for temporal evidence assessments.</summary>
public static class TemporalEvidenceLimits
{
    public const int MaximumRequirements = 64;

    // Match dbo.SecurityEvidencePathHops.EvidenceReference without widening assertion keys or versions.
    public const int MaximumEvidenceReferenceLength = 512;

    public static readonly TimeSpan MaximumClockUncertainty = TimeSpan.FromDays(1);
}
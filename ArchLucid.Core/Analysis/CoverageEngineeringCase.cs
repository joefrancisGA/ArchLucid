namespace ArchLucid.Core.Analysis;

/// <summary>Project-local engineering case, not a finding or a security disposition.</summary>
public sealed class CoverageEngineeringCase
{
    public Guid CaseId { get; init; }
    public string SubjectKey { get; init; } = string.Empty;
    public string Product { get; init; } = string.Empty;
    public string ResourceType { get; init; } = string.Empty;
    public string Dimension { get; init; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public int Severity { get; set; }
    public int? VerifiedRevision { get; set; }
    public int? GapRevision { get; set; }
    public Guid? VerifiedAssessmentId { get; set; }
    public Guid? VerifiedEvidenceArtifactId { get; set; }
    public DateTime? VerifiedObservedUtc { get; set; }
    public string? VerifiedDimension { get; set; }
    public string? ProofDimension { get; set; }
    public DateTime LastObservedUtc { get; set; }
    public string? OwnerId { get; set; }
    public string? ReviewerId { get; set; }
    public string? ReviewCode { get; set; }
    public string? FixtureDigest { get; set; }
    public Guid? ProofAssessmentId { get; set; }
    public DateTime UpdatedUtc { get; set; }
}

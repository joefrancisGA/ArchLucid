namespace ArchLucid.Core.Analysis;

/// <summary>Index entry for the original affected assessment and its exact evidence pin.</summary>
public sealed record CoverageEngineeringImpact(
    Guid AssessmentId, Guid EvidenceArtifactId, DateTime ObservedUtc, Guid? RevalidatedByAssessmentId);

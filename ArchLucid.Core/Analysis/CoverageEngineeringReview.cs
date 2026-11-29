namespace ArchLucid.Core.Analysis;

/// <summary>Owner assignment or independent engineering disposition. This is not an attestation of customer security.</summary>
public sealed record CoverageEngineeringReview(
    string? OwnerId, string Code, string? FixtureDigest, Guid? ProofAssessmentId, string? Rationale);

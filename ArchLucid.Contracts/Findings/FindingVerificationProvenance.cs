namespace ArchLucid.Contracts.Findings;

/// <summary>Historical evidence for one check. This record does not confer finding authority.</summary>
public sealed record FindingVerificationProvenance(
    VerificationSubjectKind SubjectKind,
    string SubjectId,
    VerificationMethodKind Method,
    VerificationIndependenceKind Independence,
    VerificationEvidenceOutcome Outcome,
    string? VerifierVersion,
    Guid TenantId,
    Guid WorkspaceId,
    Guid ProjectId,
    Guid SourceSnapshotId,
    Guid? EvidenceSnapshotId,
    Guid? CloudResourceId,
    Guid? EvidenceRowId,
    DateTime? CapturedUtc,
    int? MaximumCaptureAgeHours,
    string? PropertyKey,
    string? ObservedValue,
    string Limitations)
{
    public const int CurrentSchemaVersion = 1;
    public int SchemaVersion { get; init; } = CurrentSchemaVersion;
}

public enum VerificationSubjectKind
{
    Unknown,
    Finding,
    SecurityEvidencePath,
    AuditEvidenceItem,
}

public enum VerificationMethodKind
{
    Unknown,
    SelfCheck,
    IndependentModel,
    DeterministicEvidence,
    HumanAdjudication,
}

public enum VerificationIndependenceKind
{
    Unknown,
    SameGenerator,
    Independent,
}

public enum VerificationEvidenceOutcome
{
    Unknown,
    Supported,
    Contradicted,
    Untestable,
    HumanReviewRequired,
}

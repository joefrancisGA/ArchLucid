namespace ArchLucid.Contracts.ArchitectureIntelligence;

public enum StorageSharedKeyVerificationOutcome
{
    Unverified = 0,
    Verified = 1,
    Contradicted = 2,
}

/// <summary>Scoped inventory observation of the explicit Azure Storage allowSharedKeyAccess setting.</summary>
public sealed record StorageSharedKeyVerification(
    Guid CloudResourceId,
    StorageSharedKeyVerificationOutcome Outcome,
    Guid? SnapshotId = null,
    DateTime? CapturedUtc = null,
    Guid? ResourceRowId = null)
{
    public const string CurrentVerifierVersion = "azure-inventory-storage-shared-key-access/1";

    public Guid? TenantId { get; init; }
    public Guid? WorkspaceId { get; init; }
    public Guid? ProjectId { get; init; }
    public string VerifierVersion { get; init; } = CurrentVerifierVersion;
    public string PropertyKey { get; init; } = "allowSharedKeyAccess";
    public int MaximumCaptureAgeHours { get; init; } = 24;
    public bool? ObservedEnabled { get; init; }

    public bool HasBoundEvidence() =>
        CloudResourceId != Guid.Empty && SnapshotId is Guid snapshot && snapshot != Guid.Empty
        && ResourceRowId is Guid row && row != Guid.Empty && CapturedUtc is not null
        && TenantId is Guid tenant && tenant != Guid.Empty
        && WorkspaceId is Guid workspace && workspace != Guid.Empty
        && ProjectId is Guid project && project != Guid.Empty
        && VerifierVersion == CurrentVerifierVersion
        && PropertyKey == "allowSharedKeyAccess"
        && MaximumCaptureAgeHours == 24
        && (this is { Outcome: StorageSharedKeyVerificationOutcome.Verified, ObservedEnabled: false }
            or { Outcome: StorageSharedKeyVerificationOutcome.Contradicted, ObservedEnabled: true });
    public bool MatchesScope(Guid tenantId, Guid workspaceId, Guid projectId, Guid snapshotId) =>
        HasBoundEvidence() && SnapshotId == snapshotId &&
        TenantId == tenantId && WorkspaceId == workspaceId && ProjectId == projectId;
}

namespace ArchLucid.Contracts.ArchitectureIntelligence;

/// <summary>A check of the configured Azure Storage minimum TLS version, not a handshake or reachability test.</summary>
public sealed record StorageMinimumTlsVerification(
    Guid CloudResourceId,
    StorageMinimumTlsOutcome Outcome,
    Guid? SnapshotId = null,
    DateTime? CapturedUtc = null,
    Guid? ResourceRowId = null,
    string? ObservedVersion = null)
{
    public string Version { get; init; } = VerifierVersion;
    public Guid? TenantId { get; init; }
    public Guid? WorkspaceId { get; init; }
    public Guid? ProjectId { get; init; }

    public const string VerifierVersion = "azure-storage-minimum-tls/1";
    public const string ExpectedVersion = "1.2";

    public bool HasBoundEvidence() =>
        CloudResourceId != Guid.Empty && SnapshotId is Guid snapshot && snapshot != Guid.Empty &&
        ResourceRowId is Guid row && row != Guid.Empty && CapturedUtc is not null &&
        TenantId is Guid tenant && tenant != Guid.Empty &&
        WorkspaceId is Guid workspace && workspace != Guid.Empty &&
        ProjectId is Guid project && project != Guid.Empty && Version == VerifierVersion &&
        (this is { Outcome: StorageMinimumTlsOutcome.Verified, ObservedVersion: ExpectedVersion }
            or { Outcome: StorageMinimumTlsOutcome.Contradicted, ObservedVersion: "1.0" or "1.1" or "1.3" });

    public bool MatchesScope(Guid tenantId, Guid workspaceId, Guid projectId, Guid snapshotId) =>
        HasBoundEvidence() && TenantId == tenantId && WorkspaceId == workspaceId &&
        ProjectId == projectId && SnapshotId == snapshotId;
}

public enum StorageMinimumTlsOutcome
{
    Unverified,
    Verified,
    Contradicted,
}

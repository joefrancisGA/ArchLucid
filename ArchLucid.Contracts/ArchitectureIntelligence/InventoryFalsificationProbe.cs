namespace ArchLucid.Contracts.ArchitectureIntelligence;

public enum InventoryFalsificationOutcome
{
    Untestable = 0,
    Refuted = 1,
    SurvivedWithinTestedScope = 2,
    HumanReviewRequired = 3,
}

/// <summary>A counterexample test restricted to the referenced Azure inventory observation.</summary>
public sealed record InventoryFalsificationProbe(
    InventoryFalsificationOutcome Outcome,
    string Coverage,
    PublicNetworkAccessVerification? Verification)
{
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public StorageSharedKeyVerification? StorageSharedKeyAccess { get; init; }

    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public StorageMinimumTlsVerification? StorageMinimumTls { get; init; }

    public bool HasBoundSharedKeyProof(Guid tenantId, Guid workspaceId, Guid projectId, Guid snapshotId) =>
        Verification is null && StorageMinimumTls is null && StorageSharedKeyAccess is { } proof &&
        proof.MatchesScope(tenantId, workspaceId, projectId, snapshotId) &&
        (proof.Outcome, Outcome) is
            (StorageSharedKeyVerificationOutcome.Verified, InventoryFalsificationOutcome.SurvivedWithinTestedScope)
            or (StorageSharedKeyVerificationOutcome.Contradicted, InventoryFalsificationOutcome.Refuted);

    public bool HasBoundMinimumTlsProof(Guid tenantId, Guid workspaceId, Guid projectId, Guid snapshotId) =>
        Verification is null && StorageSharedKeyAccess is null && StorageMinimumTls is { } proof &&
        proof.MatchesScope(tenantId, workspaceId, projectId, snapshotId) &&
        (proof.Outcome, Outcome) is
            (StorageMinimumTlsOutcome.Verified, InventoryFalsificationOutcome.SurvivedWithinTestedScope)
            or (StorageMinimumTlsOutcome.Contradicted, InventoryFalsificationOutcome.Refuted);

    /// <summary>Validates stored or transported observations without rereading a historical snapshot.</summary>
    public bool IsValidForScope(Guid tenantId, Guid workspaceId, Guid projectId, Guid snapshotId)
    {
        if (string.IsNullOrWhiteSpace(Coverage) || !Enum.IsDefined(Outcome))
            return false;

        if (StorageMinimumTls is not null)
            return HasBoundMinimumTlsProof(tenantId, workspaceId, projectId, snapshotId);

        if (StorageSharedKeyAccess is not null)
            return HasBoundSharedKeyProof(tenantId, workspaceId, projectId, snapshotId);

        if (Verification is not { } observation)
            return Outcome is InventoryFalsificationOutcome.Untestable or InventoryFalsificationOutcome.HumanReviewRequired;

        return observation.Evidence is { } evidence &&
            observation.SnapshotId == snapshotId && observation.CapturedUtc is not null &&
            observation.CloudResourceId != Guid.Empty && evidence.ResourceRowId != Guid.Empty &&
            evidence.TenantId == tenantId && evidence.WorkspaceId == workspaceId && evidence.ProjectId == projectId &&
            !string.IsNullOrWhiteSpace(evidence.VerifierVersion) && !string.IsNullOrWhiteSpace(evidence.PropertyKey) &&
            evidence.MaximumCaptureAgeHours > 0 &&
            (Outcome, observation.Outcome) is
                (InventoryFalsificationOutcome.SurvivedWithinTestedScope, PublicNetworkAccessVerificationOutcome.Verified)
                or (InventoryFalsificationOutcome.Refuted, PublicNetworkAccessVerificationOutcome.Contradicted)
                or (InventoryFalsificationOutcome.Untestable, PublicNetworkAccessVerificationOutcome.Unverified);
    }
}

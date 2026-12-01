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

    public bool HasBoundSharedKeyProof(Guid tenantId, Guid workspaceId, Guid projectId, Guid snapshotId) =>
        Verification is null && StorageSharedKeyAccess is { } proof &&
        proof.MatchesScope(tenantId, workspaceId, projectId, snapshotId) &&
        (proof.Outcome, Outcome) is
            (StorageSharedKeyVerificationOutcome.Verified, InventoryFalsificationOutcome.SurvivedWithinTestedScope)
            or (StorageSharedKeyVerificationOutcome.Contradicted, InventoryFalsificationOutcome.Refuted);
}

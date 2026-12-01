namespace ArchLucid.Contracts.Findings;

/// <summary>A proposal, not a statement that the setting was observed.</summary>
public sealed record AgentInventoryFindingClaim(AgentInventoryClaimKind Kind, Guid CloudResourceId)
{
    public bool IsSupported => CloudResourceId != Guid.Empty &&
        Kind is AgentInventoryClaimKind.StorageMinimumTls12
            or AgentInventoryClaimKind.PublicNetworkAccessDisabled
            or AgentInventoryClaimKind.StorageSharedKeyAccessDisabled;

    public string VerifiedStatement => Kind switch
    {
        AgentInventoryClaimKind.StorageMinimumTls12 =>
            $"The inventory snapshot records configured minimum TLS 1.2 for Azure Storage resource {CloudResourceId:D}.",
        AgentInventoryClaimKind.PublicNetworkAccessDisabled =>
            $"The inventory snapshot records publicNetworkAccess disabled for Azure resource {CloudResourceId:D}.",
        AgentInventoryClaimKind.StorageSharedKeyAccessDisabled =>
            $"The inventory snapshot records allowSharedKeyAccess=false for Azure Storage resource {CloudResourceId:D}.",
        _ => string.Empty,
    };
}

public enum AgentInventoryClaimKind
{
    Unspecified = 0,
    StorageMinimumTls12 = 1,
    PublicNetworkAccessDisabled = 2,
    StorageSharedKeyAccessDisabled = 3,
}

/// <summary>Server-produced receipt for a positive, exact inventory observation.</summary>
public sealed record AgentInventoryFindingReceipt(
    string Version,
    AgentInventoryFindingClaim Claim,
    Guid RunId,
    Guid TenantId,
    Guid WorkspaceId,
    Guid ProjectId,
    Guid SnapshotId,
    Guid ResourceRowId,
    DateTime CapturedUtc)
{
    public const string VerifierVersion = "agent-inventory-finding/1";
    public const string PropertyKey = "agentInventoryFinding.independentVerification";

    public bool Matches(AgentInventoryFindingClaim? claim, string? message) =>
        Version == VerifierVersion && Claim is { IsSupported: true } &&
        Claim == claim && string.Equals(Claim.VerifiedStatement, message, StringComparison.Ordinal) &&
        RunId != Guid.Empty && TenantId != Guid.Empty && WorkspaceId != Guid.Empty &&
        ProjectId != Guid.Empty && SnapshotId != Guid.Empty && ResourceRowId != Guid.Empty &&
        CapturedUtc.Kind == DateTimeKind.Utc && CapturedUtc != default;
}

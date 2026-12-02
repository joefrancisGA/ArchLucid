using ArchLucid.Application.ArchitectureIntelligence;
using ArchLucid.Contracts.ArchitectureIntelligence;
using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.Agents.Evidence;

/// <summary>Uses the existing authorized inventory observation path, never the cited text as the fact source.</summary>
public sealed class AgentInventoryFindingVerifier(
    ScopedPublicNetworkAccessVerifier inventory,
    IScopeContextProvider scopeProvider)
{
    public async Task<AgentInventoryFindingVerification> VerifyAsync(
        string runId, AgentInventoryFindingClaim? claim, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (claim is not { IsSupported: true } || !Guid.TryParse(runId, out Guid run) || run == Guid.Empty)
            return new();

        ScopeContext scope = scopeProvider.GetCurrentScope();
        string tenant = scope.TenantId.ToString("D");
        string workspace = scope.WorkspaceId.ToString("D");
        string project = scope.ProjectId.ToString("D");

        switch (claim.Kind)
        {
            case AgentInventoryClaimKind.StorageMinimumTls12:
                StorageMinimumTlsVerification tls = await inventory.VerifyStorageTlsAsync(
                    tenant, workspace, project, runId, claim.CloudResourceId, cancellationToken);
                return tls.Outcome switch
                {
                    StorageMinimumTlsOutcome.Verified => Confirm(tls.SnapshotId, tls.ResourceRowId, tls.CapturedUtc),
                    StorageMinimumTlsOutcome.Contradicted => new(Contradiction: $"Inventory records configured minimum TLS {tls.ObservedVersion}."),
                    _ => new(),
                };
            case AgentInventoryClaimKind.PublicNetworkAccessDisabled:
                PublicNetworkAccessVerification network = await inventory.VerifyAsync(
                    tenant, workspace, project, runId, claim.CloudResourceId, cancellationToken);
                return network.Outcome switch
                {
                    PublicNetworkAccessVerificationOutcome.Verified =>
                        Confirm(network.SnapshotId, network.Evidence?.ResourceRowId, network.CapturedUtc),
                    PublicNetworkAccessVerificationOutcome.Contradicted => new(Contradiction: "Inventory records publicNetworkAccess enabled."),
                    _ => new(),
                };
            case AgentInventoryClaimKind.StorageSharedKeyAccessDisabled:
                StorageSharedKeyVerification sharedKey = await inventory.VerifyStorageSharedKeyAsync(
                    tenant, workspace, project, runId, claim.CloudResourceId, cancellationToken);
                return sharedKey.Outcome switch
                {
                    StorageSharedKeyVerificationOutcome.Verified => Confirm(sharedKey.SnapshotId, sharedKey.ResourceRowId, sharedKey.CapturedUtc),
                    StorageSharedKeyVerificationOutcome.Contradicted => new(Contradiction: "Inventory records allowSharedKeyAccess=true."),
                    _ => new(),
                };
            default:
                return new();
        }

        AgentInventoryFindingVerification Confirm(Guid? snapshot, Guid? row, DateTime? captured)
        {
            if (snapshot is not Guid snapshotId || row is not Guid rowId || captured is not DateTime capturedUtc)
                return new();

            AgentInventoryFindingReceipt receipt = new(AgentInventoryFindingReceipt.VerifierVersion,
                claim, run, scope.TenantId, scope.WorkspaceId, scope.ProjectId, snapshotId, rowId, capturedUtc);
            return receipt.Matches(claim, claim.VerifiedStatement) ? new(Receipt: receipt) : new();
        }
    }
}

public sealed record AgentInventoryFindingVerification(AgentInventoryFindingReceipt? Receipt = null, string? Contradiction = null);

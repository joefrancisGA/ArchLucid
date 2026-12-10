using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence;

/// <summary>FND-154 — load privilege inventory graph for attacker-state alternate discovery.</summary>
public static class AttackerSecurityStateInventoryPrivilegeGraphLoader
{
    public static async Task<InventoryPrivilegePathGraphSnapshot?> TryLoadForSnapshotAsync(
        IAzureInventorySnapshotRepository? inventorySnapshotRepository,
        ScopeContext scope,
        Guid snapshotId,
        CancellationToken cancellationToken = default)
    {
        if (inventorySnapshotRepository is null || snapshotId == Guid.Empty)
        {
            return null;
        }

        ArgumentNullException.ThrowIfNull(scope);

        AzureInventorySnapshotDetailReadModel? detail =
            await inventorySnapshotRepository
                .TryGetCanonicalSnapshotDetailAsync(scope, snapshotId, cancellationToken)
                .ConfigureAwait(false);

        if (detail is null)
        {
            return null;
        }

        return InventoryPrivilegePathGraph.Build(detail);
    }
}
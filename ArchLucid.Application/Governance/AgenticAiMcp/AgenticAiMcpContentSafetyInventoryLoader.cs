using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.Governance.AgenticAiMcp;

public static class AgenticAiMcpContentSafetyInventoryLoader
{
    public static async Task<bool> TryDetectContentSafetyEnabledAsync(
        ScopeContext scope,
        IAzureInventorySnapshotRepository inventorySnapshotRepository,
        Guid? azureEvidencePackageId = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(inventorySnapshotRepository);

        AzureInventorySnapshotDetailReadModel? detail =
            await TryLoadSnapshotDetailAsync(
                scope,
                inventorySnapshotRepository,
                azureEvidencePackageId,
                cancellationToken).ConfigureAwait(false);

        return AgenticAiMcpContentSafetyInventoryProbe.IsAnyCognitiveAccountContentSafetyEnabled(detail);
    }

    private static async Task<AzureInventorySnapshotDetailReadModel?> TryLoadSnapshotDetailAsync(
        ScopeContext scope,
        IAzureInventorySnapshotRepository inventorySnapshotRepository,
        Guid? azureEvidencePackageId,
        CancellationToken cancellationToken)
    {
        if (azureEvidencePackageId is Guid packageId && packageId != Guid.Empty)
        {
            AzureInventorySnapshotRecord? pinnedHeader =
                await inventorySnapshotRepository.TryGetByPackageIdAsync(scope, packageId, cancellationToken)
                    .ConfigureAwait(false);

            if (pinnedHeader is not null)
            {
                return await inventorySnapshotRepository
                    .TryGetSnapshotDetailAsync(scope, pinnedHeader.SnapshotId, cancellationToken)
                    .ConfigureAwait(false);
            }
        }

        (IReadOnlyList<AzureInventorySnapshotRecord> snapshots, int _) =
            await inventorySnapshotRepository.ListSnapshotsAsync(
                scope,
                page: 1,
                pageSize: 1,
                subscriptionId: null,
                cancellationToken).ConfigureAwait(false);

        if (snapshots.Count == 0)
            return null;

        Guid snapshotId = snapshots[0].SnapshotId;

        return await inventorySnapshotRepository.TryGetSnapshotDetailAsync(scope, snapshotId, cancellationToken)
            .ConfigureAwait(false);
    }
}
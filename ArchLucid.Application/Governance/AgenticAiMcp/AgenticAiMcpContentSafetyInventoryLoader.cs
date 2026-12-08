using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.Governance.AgenticAiMcp;

public static class AgenticAiMcpContentSafetyInventoryLoader
{
    public static async Task<bool> TryDetectContentSafetyEnabledAsync(
        ScopeContext scope,
        IAzureInventorySnapshotRepository inventorySnapshotRepository,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(inventorySnapshotRepository);

        (IReadOnlyList<AzureInventorySnapshotRecord> snapshots, int _) =
            await inventorySnapshotRepository.ListSnapshotsAsync(
                scope,
                page: 1,
                pageSize: 1,
                subscriptionId: null,
                cancellationToken).ConfigureAwait(false);

        if (snapshots.Count == 0)
            return false;

        Guid snapshotId = snapshots[0].SnapshotId;

        AzureInventorySnapshotDetailReadModel? detail =
            await inventorySnapshotRepository.TryGetSnapshotDetailAsync(scope, snapshotId, cancellationToken)
                .ConfigureAwait(false);

        return AgenticAiMcpContentSafetyInventoryProbe.IsAnyCognitiveAccountContentSafetyEnabled(detail);
    }
}
using ArchLucid.Application.OperationalDependencies;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;

using Microsoft.Extensions.Logging;

namespace ArchLucid.Application.Governance;

public sealed class ConditionalRiskAcceptanceRevalidationListener(
    ConditionalRiskAcceptanceRevalidationCoordinator coordinator,
    ConditionalRiskAcceptanceRevalidationIndexSynchronizer indexSynchronizer,
    ConditionalRiskAcceptanceRevalidationInventoryContext inventoryContext,
    OperationalDependencyGraphQuery dependencyGraphQuery,
    TimeProvider timeProvider,
    ILogger<ConditionalRiskAcceptanceRevalidationListener>? logger = null)
    : IConditionalRiskAcceptanceRevalidationListener, IConditionalRiskAcceptanceRevalidationFindingListener
{
    public async Task NotifyInventoryMaterializedAsync(
        ScopeContext scope,
        Guid inventorySnapshotId,
        AzureInventoryDiffComputeResult? diff,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);
        cancellationToken.ThrowIfCancellationRequested();

        inventoryContext.InventoryGraph = inventorySnapshotId == Guid.Empty
            ? null
            : await dependencyGraphQuery.ReadForSecureNowInventoryAsync(scope, inventorySnapshotId, cancellationToken);

        await RunSelectionAsync(
            ProjectScopeKey.From(scope),
            ConditionalRiskAcceptanceInventoryChangeAdapter.FromInventoryDiff(
                diff,
                ConditionalRiskAcceptanceRevalidationBindingMapper.ToUtcTick(timeProvider.GetUtcNow()),
                currentPolicyRevision: null),
            "inventory materialize",
            cancellationToken);
    }

    public Task NotifyFindingTouchesAsync(
        ScopeContext scope,
        IReadOnlyList<string> touchedFindingIds,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(touchedFindingIds);
        cancellationToken.ThrowIfCancellationRequested();

        inventoryContext.InventoryGraph = null;

        return RunSelectionAsync(
            ProjectScopeKey.From(scope),
            ConditionalRiskAcceptanceFindingChangeAdapter.FromFindingTouches(
                touchedFindingIds,
                ConditionalRiskAcceptanceRevalidationBindingMapper.ToUtcTick(timeProvider.GetUtcNow()),
                currentPolicyRevision: null),
            "finding touch",
            cancellationToken);
    }

    private async Task RunSelectionAsync(
        ProjectScopeKey projectScope,
        ConditionalRiskAcceptanceRevalidationSelector.ChangeSet changes,
        string trigger,
        CancellationToken cancellationToken)
    {
        await indexSynchronizer.SyncProjectScopeAsync(projectScope, cancellationToken);

        IReadOnlyList<Guid> selected =
            await coordinator.SelectRiskExceptionIdsAsync(projectScope, changes, cancellationToken);

        if (selected.Count > 0)
        {
            logger?.LogInformation(
                "FND-137 revalidation selection after {Trigger} scope {TenantId}/{WorkspaceId}/{ProjectId}: {Count} risk exceptions",
                trigger,
                projectScope.TenantId,
                projectScope.WorkspaceId,
                projectScope.ProjectId,
                selected.Count);
        }
    }
}
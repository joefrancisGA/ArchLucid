using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;

using Microsoft.Extensions.Logging;

namespace ArchLucid.Application.Governance;

public sealed class ConditionalRiskAcceptanceRevalidationInventoryListener(
    ConditionalRiskAcceptanceRevalidationCoordinator coordinator,
    ConditionalRiskAcceptanceRevalidationIndexSynchronizer indexSynchronizer,
    TimeProvider timeProvider,
    ILogger<ConditionalRiskAcceptanceRevalidationInventoryListener>? logger = null) : IConditionalRiskAcceptanceRevalidationListener
{
    public async Task NotifyInventoryMaterializedAsync(
        ScopeContext scope,
        AzureInventoryDiffComputeResult? diff,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);
        cancellationToken.ThrowIfCancellationRequested();

        ProjectScopeKey projectScope = ProjectScopeKey.From(scope);
        await indexSynchronizer.SyncProjectScopeAsync(projectScope, cancellationToken);
        int atTick = ConditionalRiskAcceptanceRevalidationBindingMapper.ToUtcTick(timeProvider.GetUtcNow());
        ConditionalRiskAcceptanceRevalidationSelector.ChangeSet changes =
            ConditionalRiskAcceptanceInventoryChangeAdapter.FromInventoryDiff(diff, atTick, currentPolicyRevision: null);

        IReadOnlyList<Guid> selected =
            await coordinator.SelectRiskExceptionIdsAsync(projectScope, changes, cancellationToken);

        if (selected.Count > 0)
        {
            logger?.LogInformation(
                "FND-137 revalidation selection after inventory materialize scope {TenantId}/{WorkspaceId}/{ProjectId}: {Count} risk exceptions",
                scope.TenantId,
                scope.WorkspaceId,
                scope.ProjectId,
                selected.Count);
        }

    }
}
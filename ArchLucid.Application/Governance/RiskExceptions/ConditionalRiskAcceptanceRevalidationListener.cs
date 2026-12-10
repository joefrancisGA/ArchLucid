using ArchLucid.Application.OperationalDependencies;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace ArchLucid.Application.Governance;

public sealed class ConditionalRiskAcceptanceRevalidationListener(
    ConditionalRiskAcceptanceRevalidationCoordinator coordinator,
    ConditionalRiskAcceptanceRevalidationIndexSynchronizer indexSynchronizer,
    ConditionalRiskAcceptanceRevalidationPostSelectionEvaluator postSelectionEvaluator,
    ConditionalRiskAcceptanceRevalidationPolicyPinState policyPinState,
    ConditionalRiskAcceptanceRevalidationInventoryContext inventoryContext,
    OperationalDependencyGraphQuery dependencyGraphQuery,
    IConditionalRiskAcceptanceCurrentPolicyRevisionResolver policyRevisionResolver,
    TimeProvider timeProvider,
    ILogger<ConditionalRiskAcceptanceRevalidationListener>? logger = null)
    : IConditionalRiskAcceptanceRevalidationListener,
        IConditionalRiskAcceptanceRevalidationFindingListener,
        IConditionalRiskAcceptanceRevalidationPolicyListener,
        IConditionalRiskAcceptanceRevalidationControlListener,
        IConditionalRiskAcceptanceRevalidationClockListener
{
    public Task NotifyClockCheckpointAsync(ScopeContext scope, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);
        cancellationToken.ThrowIfCancellationRequested();

        inventoryContext.ClearInventoryMaterializeState();

        int atTick = ConditionalRiskAcceptanceRevalidationBindingMapper.ToUtcTick(timeProvider.GetUtcNow());

        return RunSelectionAsync(
            scope,
            ConditionalRiskAcceptanceRevalidationClockChangeAdapter.FromClockCheckpoint(atTick),
            "clock checkpoint",
            cancellationToken);
    }
    public async Task NotifyInventoryMaterializedAsync(
        ScopeContext scope,
        Guid inventorySnapshotId,
        AzureInventoryDiffComputeResult? diff,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);
        cancellationToken.ThrowIfCancellationRequested();

        ConditionalRiskAcceptanceRevalidationSelector.ChangeSet inventoryChanges;
        int atTick = ConditionalRiskAcceptanceRevalidationBindingMapper.ToUtcTick(timeProvider.GetUtcNow());

        if (inventorySnapshotId == Guid.Empty)
        {
            inventoryContext.ClearInventoryMaterializeState();
            inventoryChanges = ConditionalRiskAcceptanceInventoryChangeAdapter.FromInventoryDiff(
                diff,
                atTick,
                currentPolicyRevision: null);
        }
        else
        {
            inventoryContext.InventoryGraph =
                await dependencyGraphQuery.ReadForSecureNowInventoryAsync(scope, inventorySnapshotId, cancellationToken);

            inventoryChanges = ConditionalRiskAcceptanceInventoryChangeAdapter.FromInventoryDiff(
                diff,
                atTick,
                currentPolicyRevision: null);

            IReadOnlyList<string> confirmedReplacements = inventoryChanges.ConfirmedResourceReplacements ?? [];

            inventoryContext.ConfirmedResourceReplacements = confirmedReplacements.Count == 0
                ? new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                : confirmedReplacements.ToHashSet(StringComparer.OrdinalIgnoreCase);
        }

        await RunSelectionAsync(
            scope,
            inventoryChanges,
            "inventory materialize",
            cancellationToken);
    }

    public Task NotifyControlTouchesAsync(
        ScopeContext scope,
        IReadOnlyList<string> touchedControlIds,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(touchedControlIds);
        cancellationToken.ThrowIfCancellationRequested();

        inventoryContext.ClearInventoryMaterializeState();

        int atTick = ConditionalRiskAcceptanceRevalidationBindingMapper.ToUtcTick(timeProvider.GetUtcNow());

        return RunSelectionAsync(
            scope,
            ConditionalRiskAcceptanceRevalidationControlChangeAdapter.FromControlTouches(
                touchedControlIds,
                atTick,
                currentPolicyRevision: null),
            "control evaluation",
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

        inventoryContext.ClearInventoryMaterializeState();

        int atTick = ConditionalRiskAcceptanceRevalidationBindingMapper.ToUtcTick(timeProvider.GetUtcNow());

        return RunSelectionAsync(
            scope,
            ConditionalRiskAcceptanceFindingChangeAdapter.FromFindingTouches(
                touchedFindingIds,
                atTick,
                currentPolicyRevision: null),
            "finding touch",
            cancellationToken);
    }

    public async Task NotifyPolicyPinsChangedAsync(ScopeContext scope, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);
        cancellationToken.ThrowIfCancellationRequested();

        inventoryContext.ClearInventoryMaterializeState();

        string? currentPolicyRevision = await policyRevisionResolver.ResolveAsync(scope, cancellationToken);

        if (!policyPinState.TryMarkChanged(currentPolicyRevision))
            return;

        int atTick = ConditionalRiskAcceptanceRevalidationBindingMapper.ToUtcTick(timeProvider.GetUtcNow());

        await RunSelectionAsync(
            scope,
            new ConditionalRiskAcceptanceRevalidationSelector.ChangeSet(
                TouchedFindings: [],
                TouchedControls: [],
                TouchedResources: [],
                TouchedSurfaceTokens: [],
                CurrentPolicyRevision: null,
                AtTick: atTick,
                IncompleteLineage: false),
            "policy pin",
            cancellationToken);
    }

    private async Task RunSelectionAsync(
        ScopeContext scope,
        ConditionalRiskAcceptanceRevalidationSelector.ChangeSet changes,
        string trigger,
        CancellationToken cancellationToken)
    {
        ProjectScopeKey projectScope = ProjectScopeKey.From(scope);
        string? currentPolicyRevision = await policyRevisionResolver.ResolveAsync(scope, cancellationToken);

        ConditionalRiskAcceptanceRevalidationSelector.ChangeSet expandedChanges = changes with
        {
            CurrentPolicyRevision = currentPolicyRevision,
        };

        await indexSynchronizer.SyncProjectScopeAsync(projectScope, cancellationToken);

        IReadOnlyList<Guid> selected =
            await coordinator.SelectRiskExceptionIdsAsync(projectScope, expandedChanges, cancellationToken);

        if (selected.Count > 0)
        {
            ILogger log = logger ?? NullLogger<ConditionalRiskAcceptanceRevalidationListener>.Instance;

            log.LogInformation(
                "FND-137 revalidation selection after {Trigger} scope {TenantId}/{WorkspaceId}/{ProjectId}: {Count} risk exceptions",
                trigger,
                projectScope.TenantId,
                projectScope.WorkspaceId,
                projectScope.ProjectId,
                selected.Count);

            await postSelectionEvaluator.EvaluateAndLogPreviewAsync(
                projectScope,
                selected,
                log,
                cancellationToken);
        }
    }
}
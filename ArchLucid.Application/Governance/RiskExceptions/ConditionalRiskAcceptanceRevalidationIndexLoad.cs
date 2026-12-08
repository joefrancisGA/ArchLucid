using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Data.Repositories;

namespace ArchLucid.Application.Governance;

internal static class ConditionalRiskAcceptanceRevalidationIndexLoad
{
    internal static bool RequiresFullBindingScan(ConditionalRiskAcceptanceRevalidationSelector.ChangeSet changes) =>
        changes.IncompleteLineage
        || changes.CurrentPolicyRevision is not null
        || changes.AtTick > 0;

    internal static bool HasTouchKeys(ConditionalRiskAcceptanceRevalidationSelector.ChangeSet changes) =>
        changes.TouchedFindings.Count > 0
        || changes.TouchedControls.Count > 0
        || changes.TouchedResources.Count > 0
        || changes.TouchedSurfaceTokens.Count > 0;

    internal static async Task<IReadOnlyList<ConditionalRiskAcceptanceRevalidationBindingRow>> ListBindingsAsync(
        IConditionalRiskAcceptanceRevalidationIndexStore indexStore,
        ProjectScopeKey scope,
        ConditionalRiskAcceptanceRevalidationSelector.ChangeSet expanded,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(indexStore);
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(expanded);

        if (RequiresFullBindingScan(expanded))
        {
            return await indexStore.ListBindingsAsync(scope, cancellationToken);
        }

        if (!HasTouchKeys(expanded))
            return [];

        return await indexStore.ListBindingsForTouchesAsync(
            scope,
            expanded.TouchedFindings,
            expanded.TouchedControls,
            expanded.TouchedResources,
            expanded.TouchedSurfaceTokens,
            cancellationToken);
    }
}
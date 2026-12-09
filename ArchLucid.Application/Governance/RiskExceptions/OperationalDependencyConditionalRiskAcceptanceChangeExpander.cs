using ArchLucid.Application.OperationalDependencies;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.Governance;

/// <summary>Expands inventory touches using the FND-117 operational dependency graph pinned on materialize.</summary>
public sealed class OperationalDependencyConditionalRiskAcceptanceChangeExpander(
    ConditionalRiskAcceptanceRevalidationInventoryContext inventoryContext)
    : IConditionalRiskAcceptanceRevalidationChangeExpander
{
    public ConditionalRiskAcceptanceRevalidationSelector.ChangeSet Expand(
        ProjectScopeKey scope,
        ConditionalRiskAcceptanceRevalidationSelector.ChangeSet changes)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(changes);
        ArgumentNullException.ThrowIfNull(inventoryContext);

        OperationalDependencyGraph? graph = inventoryContext.InventoryGraph;

        if (graph is not null)
        {
            OperationalDependencyScope graphScope = graph.Scope;

            if (graphScope.TenantId != scope.TenantId
                || graphScope.WorkspaceId != scope.WorkspaceId
                || graphScope.ProjectId != scope.ProjectId)
            {
                return changes;
            }
        }

        return ConditionalRiskAcceptanceRevalidationOperationalDependencyExpansion.Expand(changes, graph);
    }
}
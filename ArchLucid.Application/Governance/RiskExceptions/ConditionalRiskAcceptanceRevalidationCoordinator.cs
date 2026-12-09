using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Data.Repositories;

namespace ArchLucid.Application.Governance;

public sealed class ConditionalRiskAcceptanceRevalidationCoordinator(
    IConditionalRiskAcceptanceRevalidationIndexStore indexStore,
    IConditionalRiskAcceptanceRevalidationChangeExpander expander)
{
    public async Task<IReadOnlyList<Guid>> SelectRiskExceptionIdsAsync(
        ProjectScopeKey scope,
        ConditionalRiskAcceptanceRevalidationSelector.ChangeSet changes,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(changes);

        ConditionalRiskAcceptanceRevalidationSelector.ChangeSet expanded =
            expander.Expand(scope, changes);

        IReadOnlyList<ConditionalRiskAcceptanceRevalidationBindingRow> rows =
            await ConditionalRiskAcceptanceRevalidationIndexLoad.ListBindingsAsync(
                indexStore,
                scope,
                expanded,
                cancellationToken);

        List<ConditionalRiskAcceptanceRevalidationSelector.Binding> bindings = new(rows.Count);

        foreach (ConditionalRiskAcceptanceRevalidationBindingRow row in rows)
            bindings.Add(ConditionalRiskAcceptanceRevalidationBindingRows.ToSelectorBinding(row));

        IReadOnlyList<ConditionalRiskAcceptanceRevalidationSelector.Binding> narrowed =
            ConditionalRiskAcceptanceRevalidationIndexSelection.SelectCandidateBindings(bindings, expanded);

        IReadOnlyList<string> acceptanceIds =
            ConditionalRiskAcceptanceRevalidationSelector.Select(narrowed, expanded);

        List<Guid> riskExceptionIds = new();

        foreach (string acceptanceId in acceptanceIds)
        {
            if (Guid.TryParse(acceptanceId, out Guid riskExceptionId))
                riskExceptionIds.Add(riskExceptionId);
        }

        return riskExceptionIds;
    }
}
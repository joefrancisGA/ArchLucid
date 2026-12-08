using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.Governance;

public sealed class ConditionalRiskAcceptanceRevalidationCoordinator(
    ConditionalRiskAcceptanceRevalidationStore store,
    IConditionalRiskAcceptanceRevalidationChangeExpander expander)
{
    public IReadOnlyList<Guid> SelectRiskExceptionIds(
        ProjectScopeKey scope,
        ConditionalRiskAcceptanceRevalidationSelector.ChangeSet changes)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(changes);

        ConditionalRiskAcceptanceRevalidationSelector.ChangeSet expanded =
            expander.Expand(scope, changes);

        IReadOnlyList<ConditionalRiskAcceptanceRevalidationSelector.Binding> bindings =
            store.GetBindings(scope, expanded);

        IReadOnlyList<string> acceptanceIds =
            ConditionalRiskAcceptanceRevalidationSelector.Select(bindings, expanded);

        List<Guid> riskExceptionIds = new();

        foreach (string acceptanceId in acceptanceIds)
        {
            if (Guid.TryParse(acceptanceId, out Guid riskExceptionId))
                riskExceptionIds.Add(riskExceptionId);
        }

        return riskExceptionIds;
    }
}
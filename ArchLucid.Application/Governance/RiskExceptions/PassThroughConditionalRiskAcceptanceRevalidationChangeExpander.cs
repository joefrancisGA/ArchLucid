using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.Governance;

/// <summary>Placeholder until FND-083 dependency-graph expansion is wired.</summary>
public sealed class PassThroughConditionalRiskAcceptanceRevalidationChangeExpander
    : IConditionalRiskAcceptanceRevalidationChangeExpander
{
    public ConditionalRiskAcceptanceRevalidationSelector.ChangeSet Expand(
        ProjectScopeKey scope,
        ConditionalRiskAcceptanceRevalidationSelector.ChangeSet changes)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(changes);

        return changes;
    }
}
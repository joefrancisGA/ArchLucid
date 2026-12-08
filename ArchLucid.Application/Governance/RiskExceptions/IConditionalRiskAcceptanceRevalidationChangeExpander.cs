using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.Governance;

public interface IConditionalRiskAcceptanceRevalidationChangeExpander
{
    ConditionalRiskAcceptanceRevalidationSelector.ChangeSet Expand(
        ProjectScopeKey scope,
        ConditionalRiskAcceptanceRevalidationSelector.ChangeSet changes);
}
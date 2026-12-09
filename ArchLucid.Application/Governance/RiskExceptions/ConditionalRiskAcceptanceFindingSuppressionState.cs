using ArchLucid.Core.Governance.ConditionalRiskAcceptance;

namespace ArchLucid.Application.Governance;

/// <summary>Read-side FND-138 suppression snapshot for disposition and checklist routing.</summary>
public sealed record ConditionalRiskAcceptanceFindingSuppressionState(
    bool IsSuppressed,
    Guid? RiskExceptionId,
    ConditionalRiskAcceptanceLifecycleWireOutcome? Outcome)
{
    public static ConditionalRiskAcceptanceFindingSuppressionState None { get; } =
        new(false, null, null);
}
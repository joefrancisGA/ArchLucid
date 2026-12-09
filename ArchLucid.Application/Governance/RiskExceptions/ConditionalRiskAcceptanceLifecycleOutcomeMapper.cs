using ArchLucid.Core.Governance.ConditionalRiskAcceptance;

namespace ArchLucid.Application.Governance;

public static class ConditionalRiskAcceptanceLifecycleOutcomeMapper
{
    public static ConditionalRiskAcceptanceLifecycleWireOutcome ToLifecycleOutcome(
        ConditionalRiskAcceptanceConditionValidity.Outcome outcome) =>
        ConditionalRiskAcceptanceLifecycleWireOutcomeCodec.FromWire(
            ConditionalRiskAcceptanceConditionValidity.ToWire(outcome));
}
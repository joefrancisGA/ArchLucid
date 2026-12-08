using ArchLucid.Application.Governance;
using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Governance.ConditionalRiskAcceptance;

namespace ArchLucid.Application.Findings;

public static class ConditionalRiskAcceptanceFindingInspectEnricher
{
    public static FindingInspectResponse Enrich(
        FindingInspectResponse response,
        ConditionalRiskAcceptanceFindingSuppressionState state)
    {
        ArgumentNullException.ThrowIfNull(response);
        ArgumentNullException.ThrowIfNull(state);

        if (!state.IsSuppressed)
            return response;

        string? outcomeWire = state.Outcome is null
            ? null
            : ConditionalRiskAcceptanceLifecycleWireOutcomeCodec.ToWire(state.Outcome.Value);

        return response.CopyWithConditionalRiskAcceptanceSuppression(
            findingSuppressed: true,
            outcomeWire,
            state.RiskExceptionId);
    }
}
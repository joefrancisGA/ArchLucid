using ArchLucid.Contracts.Governance;

namespace ArchLucid.Application.Governance;

public sealed class ConditionalRiskAcceptanceApprovedConditionsProducer : IConditionalRiskAcceptanceApprovedConditionsProducer
{
    public ConditionalRiskAcceptanceConditionValidity.ApprovedConditions? TryProduce(
        RiskExceptionConditionalApprovalBasis basis) =>
        ConditionalRiskAcceptanceApprovedConditionsMapper.TryMap(basis);
}
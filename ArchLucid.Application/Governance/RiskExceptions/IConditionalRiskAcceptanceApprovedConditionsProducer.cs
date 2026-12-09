using ArchLucid.Contracts.Governance;

namespace ArchLucid.Application.Governance;

/// <summary>Durable FND-138 approved-conditions producer from recorded approval basis.</summary>
public interface IConditionalRiskAcceptanceApprovedConditionsProducer
{
    ConditionalRiskAcceptanceConditionValidity.ApprovedConditions? TryProduce(RiskExceptionConditionalApprovalBasis basis);
}
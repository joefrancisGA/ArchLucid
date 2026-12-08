using ArchLucid.Contracts.Governance;

namespace ArchLucid.Application.Governance;

internal static class ConditionalRiskAcceptanceApprovedConditionsMapper
{
    internal static ConditionalRiskAcceptanceConditionValidity.ApprovedConditions? TryMap(
        RiskExceptionConditionalApprovalBasis basis)
    {
        ArgumentNullException.ThrowIfNull(basis);

        IReadOnlyList<string> surfaces =
            ConditionalRiskAcceptanceSurfaceTokens.FromOriginalExposure(basis.OriginalExposure);

        if (surfaces.Count == 0)
            return null;

        int? materialIncrease = ConditionalRiskAcceptancePolicyLimitMaterialIncrease.TryParse(basis.PolicyLimitReference);

        if (materialIncrease is null)
            return null;

        int baselineRisk = ConditionalRiskAcceptanceObservedEvidenceAssembler.MapSeverityToRiskScore(basis.OriginalSeverity);
        bool controlRequired = !string.IsNullOrWhiteSpace(basis.CompensatingControlId);

        return new ConditionalRiskAcceptanceConditionValidity.ApprovedConditions(
            surfaces,
            baselineRisk,
            materialIncrease.Value,
            controlRequired);
    }
}
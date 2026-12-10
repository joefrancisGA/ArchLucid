using ArchLucid.Application.InfraEvidence.RemediationPortfolio;
using ArchLucid.Contracts.Architecture;

namespace ArchLucid.Application.Architecture;

/// <summary>Maps portfolio optimizer assessments to FND-143/149 API contracts.</summary>
internal static class SystemicRootCausePortfolioCompareOptionMapper
{
    internal static SystemicRootCausePortfolioOptionAssessment Map(
        PortfolioOptionAssessment row,
        IReadOnlyDictionary<string, SystemicRootCauseRemediationLayerOption> layerByOptionId,
        IReadOnlyList<string> secondOrderAdvisoryGaps)
    {
        layerByOptionId.TryGetValue(row.OptionId, out SystemicRootCauseRemediationLayerOption? layerOption);
        string status = MapStatus(row.Status);
        bool ready = string.Equals(status, "readyWithinModeledBounds", StringComparison.Ordinal);
        bool requiresSecondOrderHumanApproval = ready
            && SystemicRootCausePortfolioSecondOrderGapPolicy.RequiresHumanApprovalForReadyOption(secondOrderAdvisoryGaps);
        bool layerRequiresHumanApproval = layerOption?.RequiresHumanApproval ?? false;

        return new SystemicRootCausePortfolioOptionAssessment
        {
            OptionId = row.OptionId,
            Layer = MapLayerOut(row.Layer),
            Status = status,
            ModeledCoveragePoints = row.Plan?.ModeledCoveragePoints,
            Prerequisites = row.Prerequisites.Select(MapPrerequisite).ToList(),
            Issues = row.Issues.Select(static issue => issue.Reason).Order(StringComparer.Ordinal).ToList(),
            RequiresHumanApproval = layerRequiresHumanApproval || requiresSecondOrderHumanApproval,
            RequiresHumanApprovalForSecondOrderRisk = requiresSecondOrderHumanApproval,
        };
    }

    private static SystemicRootCausePortfolioPrerequisiteAssessment MapPrerequisite(
        PortfolioPrerequisiteAssessment row) =>
        new()
        {
            PortfolioActionId = row.ActionId,
            Requirement = row.Requirement.ToString(),
            State = row.State.ToString(),
            EvidenceId = row.EvidenceId,
        };

    private static string MapLayerOut(RemediationCausalLayer layer) =>
        layer switch
        {
            RemediationCausalLayer.SharedModule => RemediationCausalLayerKind.SharedModule,
            RemediationCausalLayer.Guardrail => RemediationCausalLayerKind.Guardrail,
            _ => RemediationCausalLayerKind.Resource,
        };

    private static string MapStatus(PortfolioOptionStatus status) =>
        status switch
        {
            PortfolioOptionStatus.ReadyWithinModeledBounds => "readyWithinModeledBounds",
            PortfolioOptionStatus.PrerequisiteFailed => "prerequisiteFailed",
            PortfolioOptionStatus.PrerequisiteUnknown => "prerequisiteUnknown",
            PortfolioOptionStatus.Infeasible => "infeasible",
            _ => "invalidSelection",
        };
}
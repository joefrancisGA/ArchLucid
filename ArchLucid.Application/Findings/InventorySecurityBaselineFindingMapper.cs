using ArchLucid.Application.Analysis;
using ArchLucid.ArtifactSynthesis.Classifiers;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Findings.Payloads;
using ArchLucid.Core.Findings;
using ArchLucid.Decisioning.Models;

namespace ArchLucid.Application.Findings;

internal static class InventorySecurityBaselineFindingMapper
{
    internal static Finding ToFinding(
        InventorySecurityBaselineFinding gap,
        string engineType,
        string findingType,
        string cloudLabel,
        InventoryTopologyResourceNodeIndex topologyNodes,
        string? policyRuleId = null)
    {
        List<string> rulesApplied = policyRuleId is null
            ? [$"{engineType}-classifier"]
            : [policyRuleId, gap.ControlFamily, $"{engineType}-classifier"];

        List<string> evidenceRefs = [];
        FindingEvidenceRefs.TryAppendInventoryResourceId(evidenceRefs, gap.ResourceId);
        FindingEvidenceRefs.TryAppendPolicyRuleId(evidenceRefs, policyRuleId);

        IReadOnlyList<string> recommendedActions = ApimIssuerRotationRecommendationBuilder.ForFinding(gap);

        return new Finding
        {
            FindingSchemaVersion = FindingsSchema.CurrentFindingVersion,
            FindingType = findingType,
            Category = "Security",
            EngineType = engineType,
            Severity = FindingSeverity.Warning,
            RecommendedActions = recommendedActions.Count == 0 ? [] : recommendedActions.ToList(),
            Title =
                $"{cloudLabel} inventory security baseline gap: {ResolveResourceTypeLabel(gap.ResourceType)}",
            Rationale =
                $"{cloudLabel} inventory resources.json cross-check flagged a security baseline gap grounded in measured inventory.",
            RelatedNodeIds = topologyNodes.Resolve(gap.ResourceId).ToList(),
            EvidenceRefs = evidenceRefs,
            PayloadType = nameof(RequirementFindingPayload),
            Payload = new RequirementFindingPayload
            {
                RequirementName = "Requirement name was not stored.",
                RequirementText = gap.Message,
                IsMandatory = false,
            },
            PolicyRuleId = policyRuleId,
            Trace = new ExplainabilityTrace
            {
                RulesApplied = rulesApplied,
                DecisionsTaken =
                [
                    $"Mapped inventory row to control family '{gap.ControlFamily}' and emitted a typed security finding.",
                ],
                Notes =
                [
                    $"Resource type: {ResolveResourceTypeLabel(gap.ResourceType)}",
                    $"Resource id: {ResolveResourceIdLabel(gap.ResourceId)}",
                    $"Control family: {ResolveControlFamilyLabel(gap.ControlFamily)}",
                    "Mandatory flag was not stored.",
                ],
            },
        };
    }

    private static string ResolveResourceTypeLabel(string? resourceType) =>
        string.IsNullOrWhiteSpace(resourceType) ? "Resource type was not stored." : resourceType.Trim();

    private static string ResolveResourceIdLabel(string? resourceId) =>
        string.IsNullOrWhiteSpace(resourceId) ? "Resource id was not stored." : resourceId.Trim();

    private static string ResolveControlFamilyLabel(string? controlFamily) =>
        string.IsNullOrWhiteSpace(controlFamily) ? "Control family was not stored." : controlFamily.Trim();
}

using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.InfraEvidence;

namespace ArchLucid.Application.Architecture;

public static class SystemicRemediationAssuranceReceiptBuilder
{
    public static SystemicRemediationAssuranceReceiptResponse Build(
        string runId,
        SystemicRootCauseCandidateResponse candidates,
        SystemicRootCauseRemediationAdvisoryResponse advisory,
        IReadOnlyDictionary<string, DurableRemediationInstanceMilestone>? remediationMilestonesByInstanceKey = null)
    {
        ArgumentNullException.ThrowIfNull(candidates);
        ArgumentNullException.ThrowIfNull(advisory);

        Dictionary<string, string> attribution = [];

        foreach (SystemicRootCauseCandidate candidate in candidates.Candidates)
        {
            string origin = MapAttributionOrigin(candidate);

            foreach (string instanceKey in candidate.AffectedTerraformResourceNodeIds
                         .Concat(candidate.AffectedObservedRuntimeNodeIds)
                         .Where(static id => !string.IsNullOrWhiteSpace(id))
                         .Distinct(StringComparer.Ordinal)
                         .Order(StringComparer.Ordinal))
            {
                attribution.TryAdd(instanceKey.ToLowerInvariant(), origin);
            }
        }

        SystemicBenefitDedupSummary dedup = advisory.BenefitDedup
            ?? SystemicRootCauseBenefitDedupCalculator.Compute(candidates.Candidates);

        List<string> coveredFindingIds = candidates.Candidates
            .SelectMany(static candidate => candidate.CorrelatedFindingIds)
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)
            .ToList();

        List<string> selectedActions = ResolveSelectedPortfolioActions(advisory);

        SystemicRemediationAssurancePlanReceipt? plan = new()
        {
            SelectedLayerOptionIds = advisory.RecommendedOptionId is null ? [] : [advisory.RecommendedOptionId],
            CoveredFindingIds = coveredFindingIds,
            Benefit = dedup.DedupedModeledCoveragePoints,
        };

        List<string> coveredInstances = attribution.Keys
            .Where(static key => !string.Equals(key, "none", StringComparison.Ordinal)
                && !string.Equals(key, "unknown", StringComparison.Ordinal))
            .Order(StringComparer.Ordinal)
            .ToList();

        SystemicRemediationAssuranceHarnessPlanReceipt harnessPlan = new()
        {
            Selected = selectedActions.Count > 0
                ? selectedActions
                : plan.SelectedLayerOptionIds,
            CoveredInstances = coveredInstances,
            Benefit = plan.Benefit,
        };

        List<SystemicRemediationAssuranceCheckpointReceipt> checkpoints =
            SystemicRemediationAssuranceCheckpointBuilder.Build(attribution, advisory);

        if (remediationMilestonesByInstanceKey is { Count: > 0 })
        {
            checkpoints.Add(SystemicRemediationAssuranceCheckpointBuilder.BuildRuntimeProjection(
                attribution,
                remediationMilestonesByInstanceKey));
        }

        List<string> gaps =
        [
            remediationMilestonesByInstanceKey is { Count: > 0 }
                ? "durable_timeline_partial"
                : checkpoints.Count < 2 ? "durable_timeline_partial" : "durable_timeline_synthetic_only",
            "securenow_world_parity_not_claimed",
        ];

        if (candidates.Candidates.Any(static c =>
                !string.Equals(c.AttributionStatus, SystemicRootCauseAttributionStatus.Confirmed, StringComparison.Ordinal)))
        {
            gaps.Add("unconfirmed_systemic_attribution_present");
        }

        return new SystemicRemediationAssuranceReceiptResponse
        {
            RunId = runId,
            AttributionByInstanceKey = attribution,
            Plan = plan,
            Worlds =
            [
                new SystemicRemediationAssuranceWorldReceipt
                {
                    WorldId = "architecture-run",
                    Attribution = attribution,
                    Plan = harnessPlan,
                    Checkpoints = checkpoints,
                },
            ],
            EvidenceGaps = gaps.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList(),
            AuthorizesExecution = false,
        };
    }

    private static List<string> ResolveSelectedPortfolioActions(SystemicRootCauseRemediationAdvisoryResponse advisory)
    {
        if (advisory.PortfolioProposalBinding is null || string.IsNullOrWhiteSpace(advisory.RecommendedOptionId))
        {
            return [];
        }

        return advisory.PortfolioProposalBinding.Actions
            .Where(action => string.Equals(action.LinkedLayerOptionId, advisory.RecommendedOptionId, StringComparison.Ordinal))
            .SelectMany(static action => action.ResolvedPortfolioActionIds)
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)
            .ToList();
    }

    private static string MapAttributionOrigin(SystemicRootCauseCandidate candidate)
    {
        if (string.Equals(
                candidate.AttributionStatus,
                SystemicRootCauseAttributionStatus.Refuted,
                StringComparison.Ordinal))
        {
            return "unknown";
        }

        if (!string.IsNullOrWhiteSpace(candidate.SharedModuleReferenceId))
        {
            return candidate.SharedModuleReferenceId.ToLowerInvariant();
        }

        return candidate.CandidateId.ToLowerInvariant();
    }
}
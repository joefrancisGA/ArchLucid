using ArchLucid.Contracts.Architecture;

namespace ArchLucid.Application.Architecture;

public static class SystemicRemediationAssuranceReceiptBuilder
{
    public static SystemicRemediationAssuranceReceiptResponse Build(
        string runId,
        SystemicRootCauseCandidateResponse candidates,
        SystemicRootCauseRemediationAdvisoryResponse advisory)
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

        SystemicRemediationAssurancePlanReceipt? plan = new()
        {
            SelectedLayerOptionIds = advisory.RecommendedOptionId is null ? [] : [advisory.RecommendedOptionId],
            CoveredFindingIds = coveredFindingIds,
            Benefit = dedup.DedupedModeledCoveragePoints,
        };

        List<string> gaps = ["durable_checkpoints_not_projected", "securenow_world_parity_not_claimed"];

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
            EvidenceGaps = gaps.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList(),
            AuthorizesExecution = false,
        };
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
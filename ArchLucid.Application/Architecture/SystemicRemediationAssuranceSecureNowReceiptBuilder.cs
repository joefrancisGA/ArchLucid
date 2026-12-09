using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.InfraEvidence;

namespace ArchLucid.Application.Architecture;

/// <summary>FND-145 SecureNow product receipt from inventory-correlated attack-path read models (not ArchLucid architecture-run projection).</summary>
public static class SystemicRemediationAssuranceSecureNowReceiptBuilder
{
    public const string Scope = "fnd145-securenow-inventory-projection";
    public const string WorldId = "securenow-inventory-evidence";

    public static SystemicRemediationAssuranceReceiptResponse Build(
        string runId,
        SystemicRootCauseCandidateResponse candidates,
        SystemicRootCauseRemediationAdvisoryResponse advisory,
        IReadOnlyDictionary<string, DurableRemediationInstanceMilestone>? remediationMilestonesByInstanceKey = null)
    {
        ArgumentNullException.ThrowIfNull(candidates);
        ArgumentNullException.ThrowIfNull(advisory);

        Dictionary<string, string> attribution = BuildSecureNowAttribution(candidates.Candidates);

        if (attribution.Count == 0)
        {
            foreach (SystemicRootCauseCandidate candidate in candidates.Candidates)
            {
                string origin = MapAttributionOrigin(candidate);

                foreach (string instanceKey in candidate.AffectedObservedRuntimeNodeIds
                             .Where(static id => !string.IsNullOrWhiteSpace(id))
                             .Distinct(StringComparer.Ordinal)
                             .Order(StringComparer.Ordinal))
                {
                    attribution.TryAdd(instanceKey.ToLowerInvariant(), origin);
                }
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
            "architecture_run_projection_not_emitted_for_securenow",
            "synthetic_fnd145_worlds_not_emulated",
            remediationMilestonesByInstanceKey is { Count: > 0 }
                ? "durable_timeline_partial"
                : checkpoints.Count < 2 ? "durable_timeline_partial" : "durable_timeline_synthetic_only",
        ];

        if (advisory.PortfolioProposalBinding?.InventorySnapshotId is not Guid snapshotId || snapshotId == Guid.Empty)
        {
            gaps.Add("inventory_snapshot_unpinned_for_securenow_receipt");
        }

        if (candidates.Candidates.Any(static c => c.CorrelatedAttackPathIds.Count == 0))
        {
            gaps.Add("attack_path_correlation_partial");
        }

        if (candidates.Candidates.Any(static c =>
                !string.Equals(c.AttributionStatus, SystemicRootCauseAttributionStatus.Confirmed, StringComparison.Ordinal)))
        {
            gaps.Add("unconfirmed_systemic_attribution_present");
        }

        return new SystemicRemediationAssuranceReceiptResponse
        {
            RunId = runId,
            Scope = Scope,
            Product = "SecureNow",
            AttributionByInstanceKey = attribution,
            Plan = plan,
            Worlds =
            [
                new SystemicRemediationAssuranceWorldReceipt
                {
                    WorldId = WorldId,
                    Attribution = attribution,
                    Plan = harnessPlan,
                    Checkpoints = checkpoints,
                },
            ],
            EvidenceGaps = gaps.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList(),
            AuthorizesExecution = false,
        };
    }

    private static Dictionary<string, string> BuildSecureNowAttribution(IReadOnlyList<SystemicRootCauseCandidate> candidates)
    {
        Dictionary<string, string> attribution = new(StringComparer.Ordinal);

        foreach (SystemicRootCauseCandidate candidate in candidates)
        {
            if (candidate.CorrelatedAttackPathIds.Count == 0)
            {
                continue;
            }

            string origin = MapAttributionOrigin(candidate);

            foreach (string pathId in candidate.CorrelatedAttackPathIds)
            {
                if (string.IsNullOrWhiteSpace(pathId))
                {
                    continue;
                }

                attribution.TryAdd(pathId.ToLowerInvariant(), origin);
            }
        }

        return attribution;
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
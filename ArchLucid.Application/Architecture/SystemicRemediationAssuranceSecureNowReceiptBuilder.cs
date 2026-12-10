using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Persistence.InfraEvidence;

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
        IReadOnlyDictionary<string, DurableRemediationInstanceMilestone>? remediationMilestonesByInstanceKey = null,
        IReadOnlyList<SecurityEvidencePathWithHops>? attackPathsWithHops = null)
    {
        ArgumentNullException.ThrowIfNull(candidates);
        ArgumentNullException.ThrowIfNull(advisory);

        (Dictionary<string, string> attribution, List<string> attributionGaps) =
            BuildSecureNowAttribution(candidates.Candidates, attackPathsWithHops);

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

        if (candidates.Candidates.Any(static c => c.CorrelatedAttackPathIds.Count > 0)
            && (attackPathsWithHops is null || attackPathsWithHops.Count == 0))
        {
            gaps.Add("attack_path_hop_bodies_unavailable");
        }

        if (candidates.Candidates.Any(static c =>
                !string.Equals(c.AttributionStatus, SystemicRootCauseAttributionStatus.Confirmed, StringComparison.Ordinal)))
        {
            gaps.Add("unconfirmed_systemic_attribution_present");
        }

        gaps.AddRange(attributionGaps);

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

    private static (Dictionary<string, string> Attribution, List<string> Gaps) BuildSecureNowAttribution(
        IReadOnlyList<SystemicRootCauseCandidate> candidates,
        IReadOnlyList<SecurityEvidencePathWithHops>? attackPathsWithHops)
    {
        Dictionary<string, string> attribution = new(StringComparer.Ordinal);
        Dictionary<string, HashSet<string>> pathIdToHopInstanceKeys = BuildPathHopInstanceKeyIndex(attackPathsWithHops);
        HashSet<string> pathsWithLoadedHopBodies = BuildPathsWithLoadedHopBodies(attackPathsWithHops);
        bool hopBodiesLoaded = attackPathsWithHops is { Count: > 0 };
        List<string> gaps = [];
        bool cloudResourceIdMissingOnLoadedPath = false;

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

                string normalizedPathId = NormalizePathId(pathId);

                if (pathIdToHopInstanceKeys.TryGetValue(normalizedPathId, out HashSet<string>? hopKeys) && hopKeys.Count > 0)
                {
                    foreach (string hopKey in hopKeys.Order(StringComparer.Ordinal))
                    {
                        attribution.TryAdd(hopKey, origin);
                    }

                    continue;
                }

                if (hopBodiesLoaded && pathsWithLoadedHopBodies.Contains(normalizedPathId))
                {
                    cloudResourceIdMissingOnLoadedPath = true;
                    continue;
                }

                if (!hopBodiesLoaded)
                {
                    attribution.TryAdd(pathId.ToLowerInvariant(), origin);
                }
            }
        }

        if (cloudResourceIdMissingOnLoadedPath)
        {
            gaps.Add("attack_path_hop_cloud_resource_id_missing");
        }

        return (attribution, gaps.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList());
    }

    private static HashSet<string> BuildPathsWithLoadedHopBodies(IReadOnlyList<SecurityEvidencePathWithHops>? attackPathsWithHops)
    {
        HashSet<string> paths = new(StringComparer.OrdinalIgnoreCase);

        if (attackPathsWithHops is null)
        {
            return paths;
        }

        foreach (SecurityEvidencePathWithHops row in attackPathsWithHops)
        {
            if (row.Hops.Count == 0)
            {
                continue;
            }

            paths.Add(row.Path.PathId.ToString("D"));
        }

        return paths;
    }

    private static Dictionary<string, HashSet<string>> BuildPathHopInstanceKeyIndex(
        IReadOnlyList<SecurityEvidencePathWithHops>? attackPathsWithHops)
    {
        Dictionary<string, HashSet<string>> index = new(StringComparer.OrdinalIgnoreCase);

        if (attackPathsWithHops is null)
        {
            return index;
        }

        foreach (SecurityEvidencePathWithHops row in attackPathsWithHops)
        {
            string pathKey = row.Path.PathId.ToString("D");

            foreach (SecurityEvidencePathHopRecord hop in row.Hops)
            {
                if (hop.CloudResourceId is not Guid cloudResourceId || cloudResourceId == Guid.Empty)
                {
                    continue;
                }

                if (!index.TryGetValue(pathKey, out HashSet<string>? hopKeys))
                {
                    hopKeys = new HashSet<string>(StringComparer.Ordinal);
                    index[pathKey] = hopKeys;
                }

                hopKeys.Add(cloudResourceId.ToString("D").ToLowerInvariant());
            }
        }

        return index;
    }

    private static string NormalizePathId(string pathId) =>
        Guid.TryParse(pathId, out Guid parsed) ? parsed.ToString("D") : pathId.Trim();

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
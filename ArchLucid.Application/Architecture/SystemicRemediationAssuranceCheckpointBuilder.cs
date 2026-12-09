using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.InfraEvidence;

namespace ArchLucid.Application.Architecture;

public static class SystemicRemediationAssuranceCheckpointBuilder
{
    public static List<SystemicRemediationAssuranceCheckpointReceipt> Build(
        IReadOnlyDictionary<string, string> attribution,
        SystemicRootCauseRemediationAdvisoryResponse advisory)
    {
        ArgumentNullException.ThrowIfNull(attribution);
        ArgumentNullException.ThrowIfNull(advisory);

        Dictionary<string, SystemicRemediationAssuranceInstanceCheckpointReceipt> baseline = [];

        foreach (KeyValuePair<string, string> entry in attribution.OrderBy(static row => row.Key, StringComparer.Ordinal))
        {
            string state = entry.Value is "unknown" or "none" ? "unaffected" : "open";

            baseline[entry.Key] = new SystemicRemediationAssuranceInstanceCheckpointReceipt
            {
                State = state,
                Milestones = [],
            };
        }

        List<SystemicRemediationAssuranceCheckpointReceipt> checkpoints =
        [
            new() { At = 0, Instances = baseline },
        ];

        SystemicRootCauseRemediationLayerOption? recommended = advisory.LayerOptions
            .FirstOrDefault(row => string.Equals(row.OptionId, advisory.RecommendedOptionId, StringComparison.Ordinal));

        if (recommended is not null
            && !recommended.RequiresHumanApproval
            && advisory.PortfolioProposalBinding?.InventorySnapshotId is Guid snapshotId
            && snapshotId != Guid.Empty)
        {
            Dictionary<string, SystemicRemediationAssuranceInstanceCheckpointReceipt> planBound = [];

            foreach (KeyValuePair<string, string> entry in attribution.OrderBy(static row => row.Key, StringComparer.Ordinal))
            {
                if (entry.Value is "unknown" or "none")
                {
                    planBound[entry.Key] = new SystemicRemediationAssuranceInstanceCheckpointReceipt
                    {
                        State = "unaffected",
                        Milestones = [],
                    };

                    continue;
                }

                planBound[entry.Key] = new SystemicRemediationAssuranceInstanceCheckpointReceipt
                {
                    State = "pending",
                    Milestones = ["plan-approved"],
                };
            }

            checkpoints.Add(new SystemicRemediationAssuranceCheckpointReceipt
            {
                At = 1,
                Instances = planBound,
            });
        }

        return checkpoints;
    }

    public static SystemicRemediationAssuranceCheckpointReceipt BuildRuntimeProjection(
        IReadOnlyDictionary<string, string> attribution,
        IReadOnlyDictionary<string, DurableRemediationInstanceMilestone> remediationMilestonesByInstanceKey)
    {
        ArgumentNullException.ThrowIfNull(attribution);
        ArgumentNullException.ThrowIfNull(remediationMilestonesByInstanceKey);

        Dictionary<string, SystemicRemediationAssuranceInstanceCheckpointReceipt> instances = [];

        foreach (KeyValuePair<string, string> entry in attribution.OrderBy(static row => row.Key, StringComparer.Ordinal))
        {
            if (entry.Value is "unknown" or "none")
            {
                instances[entry.Key] = new SystemicRemediationAssuranceInstanceCheckpointReceipt
                {
                    State = "unaffected",
                    Milestones = [],
                };

                continue;
            }

            if (!remediationMilestonesByInstanceKey.TryGetValue(entry.Key, out DurableRemediationInstanceMilestone? milestone))
            {
                instances[entry.Key] = new SystemicRemediationAssuranceInstanceCheckpointReceipt
                {
                    State = "open",
                    Milestones = [],
                };

                continue;
            }

            (string state, List<string> milestones) = MapMilestone(milestone.MilestoneStatus);
            instances[entry.Key] = new SystemicRemediationAssuranceInstanceCheckpointReceipt
            {
                State = state,
                Milestones = milestones,
            };
        }

        return new SystemicRemediationAssuranceCheckpointReceipt
        {
            At = 2,
            Instances = instances,
        };
    }

    private static (string State, List<string> Milestones) MapMilestone(string milestoneStatus) =>
        milestoneStatus switch
        {
            DurableRemediationMilestoneStatus.Verified => ("effective", ["deployed-corrected", "runtime-effective"]),
            DurableRemediationMilestoneStatus.Deployed => ("pending", ["deployed-corrected"]),
            DurableRemediationMilestoneStatus.SourceCorrected => ("pending", ["source-corrected"]),
            _ => ("open", []),
        };
}
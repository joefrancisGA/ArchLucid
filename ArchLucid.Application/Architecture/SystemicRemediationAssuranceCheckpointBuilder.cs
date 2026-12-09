using ArchLucid.Contracts.Architecture;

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
}
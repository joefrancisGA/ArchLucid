using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

/// <summary>
///     Greedy ordered cut-point sequence: model removal, re-rank, repeat (TB-2410). Simulation only.
/// </summary>
public static class OrderedSecureNowRemediationPathPlanner
{
    public static OrderedSecureNowRemediationPlan Plan(
        IReadOnlyList<(SecurityEvidencePathRecord Path, IReadOnlyList<SecurityEvidencePathHopRecord> Hops)> rankedPaths,
        IReadOnlyDictionary<Guid, string?> resourceTypesByCloudResourceId,
        OrderedSecureNowRemediationPathOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(rankedPaths);
        ArgumentNullException.ThrowIfNull(resourceTypesByCloudResourceId);

        OrderedSecureNowRemediationPathOptions effective = options ?? new OrderedSecureNowRemediationPathOptions();
        int maxSteps = Math.Max(0, effective.MaxSteps);
        int stopThreshold = Math.Max(0, effective.StopWhenRemainingPathsAtOrBelow);

        List<(SecurityEvidencePathRecord Path, IReadOnlyList<SecurityEvidencePathHopRecord> Hops)> active =
            rankedPaths.ToList();

        int initialCount = active.Count;
        List<OrderedSecureNowRemediationStep> steps = [];

        for (int stepIndex = 1; stepIndex <= maxSteps && active.Count > stopThreshold; stepIndex++)
        {
            IReadOnlyList<SecurityEvidenceCutPointCandidate> candidates =
                SecurityEvidenceCutPointAnalyzer.Analyze(active, resourceTypesByCloudResourceId);

            if (candidates.Count == 0)
            {
                break;
            }

            SecurityEvidenceCutPointCandidate top = candidates[0];
            int collapseCount = top.CollapsedPathIds.Count;

            if (collapseCount <= 0)
            {
                break;
            }

            HashSet<Guid> collapsed = top.CollapsedPathIds;
            active = active.Where(tuple => !collapsed.Contains(tuple.Path.PathId)).ToList();

            steps.Add(new OrderedSecureNowRemediationStep
            {
                StepIndex = stepIndex,
                CutKey = top.CutKey,
                CutKind = top.CutKind.ToString(),
                PathsCollapsedCount = collapseCount,
                CollapsedPathIds = collapsed.OrderBy(id => id).ToArray(),
                EvidenceReferences = top.EvidenceReferences.OrderBy(reference => reference, StringComparer.Ordinal).ToArray(),
                OperationalCostClass = top.OperationalCostClass.ToString(),
                RemainingPathCountAfterStep = active.Count,
                SimulationDisclaimer = OrderedSecureNowRemediationStep.DefaultSimulationDisclaimer,
            });
        }

        return new OrderedSecureNowRemediationPlan
        {
            RuleVersion = SecurityEvidenceCutPointConstants.RuleVersion,
            InitialPathCount = initialCount,
            FinalRemainingPathCount = active.Count,
            Steps = steps,
        };
    }
}
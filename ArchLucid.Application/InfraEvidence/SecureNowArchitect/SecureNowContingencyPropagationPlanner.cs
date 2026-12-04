using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

/// <summary>
///     Simulates N-1 / selective N-2 loss over ranked SecureNow paths by removing paths that traverse matching nodes (TB-2413).
/// </summary>
public static class SecureNowContingencyPropagationPlanner
{
    public static SecureNowContingencyPropagationResult Propagate(
        IReadOnlyList<(SecurityEvidencePathRecord Path, IReadOnlyList<SecurityEvidencePathHopRecord> Hops)> rankedPaths,
        IReadOnlyList<SecureNowContingencyHypothesis> hypotheses)
    {
        ArgumentNullException.ThrowIfNull(rankedPaths);
        ArgumentNullException.ThrowIfNull(hypotheses);

        List<(SecurityEvidencePathRecord Path, IReadOnlyList<SecurityEvidencePathHopRecord> Hops)> active =
            rankedPaths.ToList();

        int initial = active.Count;
        List<SecureNowContingencyStep> steps = [];
        int stepIndex = 0;

        foreach (SecureNowContingencyHypothesis hypothesis in hypotheses.OrderBy(h => h.Kind).ThenBy(h => h.NodeIdPattern, StringComparer.Ordinal))
        {
            if (hypothesis is null || string.IsNullOrWhiteSpace(hypothesis.NodeIdPattern))
            {
                continue;
            }

            string pattern = hypothesis.NodeIdPattern.Trim();
            int depth = Math.Max(1, hypothesis.Depth);

            for (int wave = 0; wave < depth && active.Count > 0; wave++)
            {
                stepIndex++;
                HashSet<Guid> removed = [];

                foreach ((SecurityEvidencePathRecord path, IReadOnlyList<SecurityEvidencePathHopRecord> hops) in active)
                {
                    if (PathTraversesPattern(hops, pattern))
                    {
                        removed.Add(path.PathId);
                    }
                }

                if (removed.Count == 0)
                {
                    break;
                }

                active = active.Where(tuple => !removed.Contains(tuple.Path.PathId)).ToList();

                steps.Add(new SecureNowContingencyStep
                {
                    StepIndex = stepIndex,
                    Kind = hypothesis.Kind.ToString(),
                    NodeIdPattern = pattern,
                    PathsRemovedCount = removed.Count,
                    RemovedPathIds = removed.OrderBy(id => id).ToArray(),
                    RemainingPathCountAfterStep = active.Count,
                    SimulationDisclaimer = SecureNowContingencyStep.DefaultSimulationDisclaimer,
                });
            }
        }

        return new SecureNowContingencyPropagationResult
        {
            InitialPathCount = initial,
            RemainingPathCount = active.Count,
            Steps = steps,
        };
    }

    internal static bool PathTraversesPattern(IReadOnlyList<SecurityEvidencePathHopRecord> hops, string pattern)
    {
        foreach (SecurityEvidencePathHopRecord hop in hops)
        {
            if (hop is null)
            {
                continue;
            }

            if (NodeMatches(hop.FromNodeId, pattern) || NodeMatches(hop.ToNodeId, pattern))
            {
                return true;
            }
        }

        return false;
    }

    private static bool NodeMatches(string? nodeId, string pattern) =>
        !string.IsNullOrWhiteSpace(nodeId)
        && nodeId.Contains(pattern, StringComparison.OrdinalIgnoreCase);
}
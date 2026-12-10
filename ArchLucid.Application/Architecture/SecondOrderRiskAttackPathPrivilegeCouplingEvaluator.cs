using ArchLucid.Contracts.Architecture;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.Architecture;

/// <summary>FND-150: couples correlated attack-path commonality to portfolio-aligned privilege concentration gaps.</summary>
internal static class SecondOrderRiskAttackPathPrivilegeCouplingEvaluator
{
    internal sealed record Result(
        IReadOnlyList<string> SecondOrderAdvisoryGaps,
        IReadOnlyList<string> EvidenceGaps);

    internal static Result Evaluate(
        IReadOnlyList<SystemicRootCauseCandidate> candidates,
        IReadOnlyList<SecurityEvidencePathWithHops>? attackPathsWithHops)
    {
        if (candidates.Count == 0)
        {
            return new Result([], []);
        }

        List<string> advisoryGaps = [];
        List<string> evidenceGaps = [];
        Dictionary<string, int> pathCandidateCounts = BuildPathCandidateCounts(candidates);

        foreach (KeyValuePair<string, int> row in pathCandidateCounts.Where(static pair => pair.Value >= 2))
        {
            advisoryGaps.Add($"privilege_concentration_hypothesis:path:{row.Key}");
        }

        bool anyCandidateHasPaths = candidates.Any(static c => c.CorrelatedAttackPathIds.Count > 0);

        if (anyCandidateHasPaths && (attackPathsWithHops is null || attackPathsWithHops.Count == 0))
        {
            evidenceGaps.Add("attack_path_hop_bodies_unavailable_for_privilege_coupling");
            return OrderResult(advisoryGaps, evidenceGaps);
        }

        if (attackPathsWithHops is { Count: > 0 })
        {
            advisoryGaps.AddRange(
                BuildResourceConcentrationGaps(pathCandidateCounts, attackPathsWithHops));
        }

        return OrderResult(advisoryGaps, evidenceGaps);
    }

    private static Dictionary<string, int> BuildPathCandidateCounts(IReadOnlyList<SystemicRootCauseCandidate> candidates)
    {
        Dictionary<string, int> counts = new(StringComparer.OrdinalIgnoreCase);

        foreach (SystemicRootCauseCandidate candidate in candidates)
        {
            foreach (string pathId in candidate.CorrelatedAttackPathIds)
            {
                if (string.IsNullOrWhiteSpace(pathId))
                {
                    continue;
                }

                string normalized = NormalizePathId(pathId);

                counts.TryGetValue(normalized, out int current);
                counts[normalized] = current + 1;
            }
        }

        return counts;
    }

    private static IEnumerable<string> BuildResourceConcentrationGaps(
        IReadOnlyDictionary<string, int> pathCandidateCounts,
        IReadOnlyList<SecurityEvidencePathWithHops> attackPathsWithHops)
    {
        Dictionary<string, HashSet<string>> resourceToSharedPaths = new(StringComparer.Ordinal);

        foreach (SecurityEvidencePathWithHops row in attackPathsWithHops)
        {
            string pathKey = row.Path.PathId.ToString("D");

            if (!pathCandidateCounts.TryGetValue(pathKey, out int candidateCount) || candidateCount < 2)
            {
                continue;
            }

            foreach (SecurityEvidencePathHopRecord hop in row.Hops)
            {
                if (hop.CloudResourceId is not Guid cloudResourceId || cloudResourceId == Guid.Empty)
                {
                    continue;
                }

                string resourceKey = cloudResourceId.ToString("D").ToLowerInvariant();

                if (!resourceToSharedPaths.TryGetValue(resourceKey, out HashSet<string>? paths))
                {
                    paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    resourceToSharedPaths[resourceKey] = paths;
                }

                paths.Add(pathKey);
            }
        }

        foreach (KeyValuePair<string, HashSet<string>> row in resourceToSharedPaths.Where(static pair => pair.Value.Count > 0))
        {
            yield return $"privilege_concentration:resource:{row.Key}";
        }
    }

    private static Result OrderResult(List<string> advisoryGaps, List<string> evidenceGaps) =>
        new(
            advisoryGaps.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList(),
            evidenceGaps.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList());

    private static string NormalizePathId(string pathId) =>
        Guid.TryParse(pathId, out Guid parsed) ? parsed.ToString("D") : pathId.Trim();
}
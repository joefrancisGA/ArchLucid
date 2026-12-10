using ArchLucid.Contracts.Architecture;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.Architecture;

/// <summary>FND-147 incremental invalidation: retained vs dropped correlated attack paths for recommended option scope.</summary>
internal static class SecondOrderRiskAttackPathIncrementalInvalidationEvaluator
{
    internal const int MaxTokensPerKind = 8;

    internal static List<string> Evaluate(
        IReadOnlyList<SystemicRootCauseCandidate> candidates,
        string? recommendedOptionId,
        IReadOnlyList<SecurityEvidencePathWithHops>? attackPathsWithHops)
    {
        if (candidates.Count == 0 || string.IsNullOrWhiteSpace(recommendedOptionId))
        {
            return [];
        }

        string? focusedCandidateId = SecondOrderRiskRecommendedOptionBinding.TryExtractCandidateId(recommendedOptionId);

        if (focusedCandidateId is null)
        {
            return [];
        }

        HashSet<string> baselinePaths = new(StringComparer.OrdinalIgnoreCase);
        HashSet<string> proposedPaths = new(StringComparer.OrdinalIgnoreCase);

        foreach (SystemicRootCauseCandidate candidate in candidates)
        {
            foreach (string pathId in NormalizePaths(candidate.CorrelatedAttackPathIds))
            {
                baselinePaths.Add(pathId);
            }

            if (!string.Equals(candidate.CandidateId, focusedCandidateId, StringComparison.Ordinal))
            {
                continue;
            }

            foreach (string pathId in NormalizePaths(candidate.CorrelatedAttackPathIds))
            {
                proposedPaths.Add(pathId);
            }
        }

        if (proposedPaths.Count == 0)
        {
            return [];
        }

        List<string> gaps = [];
        HashSet<string> invalidated = baselinePaths.Except(proposedPaths, StringComparer.OrdinalIgnoreCase).ToHashSet(StringComparer.OrdinalIgnoreCase);
        HashSet<string> retained = baselinePaths.Intersect(proposedPaths, StringComparer.OrdinalIgnoreCase).ToHashSet(StringComparer.OrdinalIgnoreCase);

        AppendTokens(gaps, "attack_path_incremental:invalidated:", invalidated);
        AppendTokens(gaps, "attack_path_incremental:retained:", retained);

        if (invalidated.Count > 0 && attackPathsWithHops is { Count: > 0 })
        {
            AppendUnresolvedInvalidation(gaps, invalidated, attackPathsWithHops);
        }

        return gaps.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList();
    }

    private static void AppendUnresolvedInvalidation(
        List<string> gaps,
        HashSet<string> invalidatedPaths,
        IReadOnlyList<SecurityEvidencePathWithHops> attackPathsWithHops)
    {
        int unresolvedCount = 0;

        foreach (SecurityEvidencePathWithHops row in attackPathsWithHops)
        {
            string pathKey = row.Path.PathId.ToString("D");

            if (!invalidatedPaths.Contains(pathKey))
            {
                continue;
            }

            if (row.Hops.Count == 0)
            {
                continue;
            }

            bool hasCloudResource = row.Hops.Any(static hop =>
                hop.CloudResourceId is Guid cloudResourceId && cloudResourceId != Guid.Empty);

            if (!hasCloudResource)
            {
                gaps.Add($"attack_path_incremental:unresolved:{pathKey}");
                unresolvedCount++;

                if (unresolvedCount >= MaxTokensPerKind)
                {
                    return;
                }
            }
        }
    }

    private static void AppendTokens(List<string> gaps, string prefix, IEnumerable<string> pathIds)
    {
        int count = 0;

        foreach (string pathId in pathIds.Order(StringComparer.Ordinal))
        {
            gaps.Add($"{prefix}{pathId}");
            count++;

            if (count >= MaxTokensPerKind)
            {
                return;
            }
        }
    }

    private static IEnumerable<string> NormalizePaths(IReadOnlyList<string> pathIds) =>
        pathIds
            .Where(static id => !string.IsNullOrWhiteSpace(id))
            .Select(static id => Guid.TryParse(id, out Guid parsed) ? parsed.ToString("D") : id.Trim());
}
using ArchLucid.Contracts.Architecture;

namespace ArchLucid.Application.Architecture;

/// <summary>FND-147/FND-150: bounded baseline-vs-recommended attack-path delta tokens for second-order receipts.</summary>
internal static class SecondOrderRiskAttackPathCounterfactualEvaluator
{
    internal const int MaxDeltaTokens = 8;

    internal static List<string> Evaluate(
        IReadOnlyList<SystemicRootCauseCandidate> candidates,
        string? recommendedOptionId)
    {
        if (candidates.Count == 0 || string.IsNullOrWhiteSpace(recommendedOptionId))
        {
            return [];
        }

        string? focusedCandidateId = TryExtractCandidateId(recommendedOptionId.Trim());

        if (focusedCandidateId is null)
        {
            return [];
        }

        HashSet<string> baselinePaths = new(StringComparer.OrdinalIgnoreCase);
        HashSet<string> proposedPaths = new(StringComparer.OrdinalIgnoreCase);

        foreach (SystemicRootCauseCandidate candidate in candidates)
        {
            IEnumerable<string> pathIds = candidate.CorrelatedAttackPathIds
                .Where(static id => !string.IsNullOrWhiteSpace(id))
                .Select(NormalizePathId);

            foreach (string pathId in pathIds)
            {
                baselinePaths.Add(pathId);
            }

            if (!string.Equals(candidate.CandidateId, focusedCandidateId, StringComparison.Ordinal))
            {
                continue;
            }

            foreach (string pathId in pathIds)
            {
                proposedPaths.Add(pathId);
            }
        }

        if (proposedPaths.Count == 0)
        {
            return [];
        }

        List<string> gaps = [];

        foreach (string removed in baselinePaths.Except(proposedPaths, StringComparer.OrdinalIgnoreCase).Order(StringComparer.Ordinal))
        {
            gaps.Add($"attack_path_counterfactual:removed:{removed}");

            if (gaps.Count >= MaxDeltaTokens)
            {
                return gaps;
            }
        }

        foreach (string introduced in proposedPaths.Except(baselinePaths, StringComparer.OrdinalIgnoreCase).Order(StringComparer.Ordinal))
        {
            gaps.Add($"attack_path_counterfactual:introduced:{introduced}");

            if (gaps.Count >= MaxDeltaTokens)
            {
                return gaps;
            }
        }

        return gaps;
    }

    private static string? TryExtractCandidateId(string recommendedOptionId)
    {
        const string sharedPrefix = "shared-module:";
        const string resourcePrefix = "resource:";
        const string guardrailPrefix = "guardrail:";

        if (recommendedOptionId.StartsWith(sharedPrefix, StringComparison.Ordinal))
        {
            return recommendedOptionId[sharedPrefix.Length..].Trim();
        }

        if (recommendedOptionId.StartsWith(resourcePrefix, StringComparison.Ordinal))
        {
            return ExtractCandidateBeforeSuffix(recommendedOptionId[resourcePrefix.Length..]);
        }

        if (recommendedOptionId.StartsWith(guardrailPrefix, StringComparison.Ordinal))
        {
            return ExtractCandidateBeforeSuffix(recommendedOptionId[guardrailPrefix.Length..]);
        }

        return null;
    }

    private static string? ExtractCandidateBeforeSuffix(string remainder)
    {
        int delimiter = remainder.IndexOf(':', StringComparison.Ordinal);

        if (delimiter <= 0)
        {
            return remainder.Trim().Length == 0 ? null : remainder.Trim();
        }

        return remainder[..delimiter].Trim();
    }

    private static string NormalizePathId(string pathId) =>
        Guid.TryParse(pathId, out Guid parsed) ? parsed.ToString("D") : pathId.Trim();
}
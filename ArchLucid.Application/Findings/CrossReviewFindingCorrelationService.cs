using ArchLucid.Contracts.Findings;

namespace ArchLucid.Application.Findings;

/// <inheritdoc cref="ICrossReviewFindingCorrelationService" />
public sealed class CrossReviewFindingCorrelationService : ICrossReviewFindingCorrelationService
{
    /// <inheritdoc />
    public CrossReviewFindingCorrelationResult Correlate(
        IReadOnlyList<ArchitectureFinding> leftFindings,
        IReadOnlyList<ArchitectureFinding> rightFindings)
    {
        ArgumentNullException.ThrowIfNull(leftFindings);
        ArgumentNullException.ThrowIfNull(rightFindings);

        CrossReviewFindingCorrelationResult result = new();
        List<ArchitectureFinding> left = UniqueFindingsById(leftFindings);
        List<ArchitectureFinding> right = UniqueFindingsById(rightFindings);
        Dictionary<string, FindingCorrelationPair> leftMatches = new(StringComparer.OrdinalIgnoreCase);
        HashSet<string> matchedRightIds = new(StringComparer.OrdinalIgnoreCase);

        Dictionary<string, Queue<ArchitectureFinding>> rightByDedupeKey = BuildDedupeIndex(right);
        Dictionary<string, Queue<ArchitectureFinding>> rightByFuzzyKey = BuildFuzzyIndex(right);

        // A possible match must not consume a candidate needed for a policy match later in the input.
        foreach (ArchitectureFinding leftFinding in left)
        {
            string? dedupeKey = NormalizedFindingFingerprintNormalizer.TryBuildDedupeKey(leftFinding);

            if (dedupeKey is not null
                && rightByDedupeKey.TryGetValue(dedupeKey, out Queue<ArchitectureFinding>? policyQueue)
                && TryDequeueUnmatched(policyQueue, matchedRightIds, out ArchitectureFinding rightMatch))
            {
                leftMatches.Add(leftFinding.FindingId, CreatePair(
                    leftFinding, rightMatch, FindingCorrelationMethod.PolicyRuleAndFingerprint, dedupeKey));
                matchedRightIds.Add(rightMatch.FindingId);
            }
        }

        foreach (ArchitectureFinding leftFinding in left)
        {
            if (leftMatches.ContainsKey(leftFinding.FindingId))
                continue;

            string fuzzyKey = NormalizedFindingFingerprintNormalizer.NormalizeFuzzyKey(leftFinding);

            if (rightByFuzzyKey.TryGetValue(fuzzyKey, out Queue<ArchitectureFinding>? fuzzyQueue)
                && TryDequeueUnmatched(fuzzyQueue, matchedRightIds, out ArchitectureFinding fuzzyMatch))
            {
                string pairDedupeKey = NormalizedFindingFingerprintNormalizer.TryBuildDedupeKey(leftFinding) ?? fuzzyKey;
                leftMatches.Add(leftFinding.FindingId, CreatePair(
                    leftFinding, fuzzyMatch, FindingCorrelationMethod.MessageCategoryFuzzy, pairDedupeKey));
                matchedRightIds.Add(fuzzyMatch.FindingId);
            }
        }

        foreach (ArchitectureFinding leftFinding in left)
        {
            if (leftMatches.TryGetValue(leftFinding.FindingId, out FindingCorrelationPair? pair))
                result.MatchedPairs.Add(pair);
            else
                result.UnmatchedLeftFindingIds.Add(leftFinding.FindingId);
        }

        foreach (ArchitectureFinding rightFinding in right)
        {
            if (!matchedRightIds.Contains(rightFinding.FindingId))
                result.UnmatchedRightFindingIds.Add(rightFinding.FindingId);
        }

        result.PolicyRuleMatchCount = result.MatchedPairs.Count(pair =>
            pair.Method == FindingCorrelationMethod.PolicyRuleAndFingerprint);

        result.FuzzyMatchCount = result.MatchedPairs.Count(pair =>
            pair.Method == FindingCorrelationMethod.MessageCategoryFuzzy);

        return result;
    }

    private static List<ArchitectureFinding> UniqueFindingsById(IReadOnlyList<ArchitectureFinding> findings)
    {
        // The lifecycle resolver also reads the first row for each case-insensitive finding ID.
        HashSet<string> ids = new(StringComparer.OrdinalIgnoreCase);
        List<ArchitectureFinding> unique = [];
        foreach (ArchitectureFinding finding in findings)
        {
            if (!string.IsNullOrWhiteSpace(finding.FindingId) && ids.Add(finding.FindingId))
                unique.Add(finding);
        }

        return unique;
    }

    private static Dictionary<string, Queue<ArchitectureFinding>> BuildDedupeIndex(
        IReadOnlyList<ArchitectureFinding> findings)
    {
        Dictionary<string, Queue<ArchitectureFinding>> index = new(StringComparer.OrdinalIgnoreCase);

        foreach (ArchitectureFinding finding in findings)
        {
            string? dedupeKey = NormalizedFindingFingerprintNormalizer.TryBuildDedupeKey(finding);

            if (dedupeKey is null)
                continue;

            if (!index.TryGetValue(dedupeKey, out Queue<ArchitectureFinding>? queue))
            {
                queue = new Queue<ArchitectureFinding>();
                index[dedupeKey] = queue;
            }

            queue.Enqueue(finding);
        }

        return index;
    }

    private static Dictionary<string, Queue<ArchitectureFinding>> BuildFuzzyIndex(
        IReadOnlyList<ArchitectureFinding> findings)
    {
        Dictionary<string, Queue<ArchitectureFinding>> index = new(StringComparer.OrdinalIgnoreCase);

        foreach (ArchitectureFinding finding in findings)
        {
            string fuzzyKey = NormalizedFindingFingerprintNormalizer.NormalizeFuzzyKey(finding);

            if (!index.TryGetValue(fuzzyKey, out Queue<ArchitectureFinding>? queue))
            {
                queue = new Queue<ArchitectureFinding>();
                index[fuzzyKey] = queue;
            }

            queue.Enqueue(finding);
        }

        return index;
    }

    private static bool TryDequeueUnmatched(
        Queue<ArchitectureFinding> queue,
        HashSet<string> matchedRightIds,
        out ArchitectureFinding match)
    {
        while (queue.Count > 0)
        {
            ArchitectureFinding candidate = queue.Dequeue();

            if (string.IsNullOrWhiteSpace(candidate.FindingId))
                continue;

            if (matchedRightIds.Contains(candidate.FindingId))
                continue;

            match = candidate;

            return true;
        }

        match = null!;

        return false;
    }

    private static FindingCorrelationPair CreatePair(
        ArchitectureFinding leftFinding,
        ArchitectureFinding rightFinding,
        FindingCorrelationMethod method,
        string dedupeKey) =>
        new()
        {
            LeftFindingId = leftFinding.FindingId,
            RightFindingId = rightFinding.FindingId,
            Method = method,
            DedupeKey = dedupeKey,
        };
}

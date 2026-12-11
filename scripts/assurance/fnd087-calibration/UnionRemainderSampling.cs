using System.Text.Json;

internal static class UnionRemainderSampling
{
    public static BelowCutoffSampling.Result? Describe(string cohortId, BelowCutoffSampling.Request request, string[][] baselineGroups,
        string[] baselineIncluded, string[] candidateIncluded, Dictionary<string, Finding> findingsById)
    {
        if (baselineIncluded.Length != baselineIncluded.Distinct(StringComparer.Ordinal).Count())
            return new BelowCutoffSampling.Result(Withheld("duplicate_baseline_included"), [], []);

        if (candidateIncluded.Length != candidateIncluded.Distinct(StringComparer.Ordinal).Count())
            return new BelowCutoffSampling.Result(Withheld("duplicate_candidate_included"), [], []);

        HashSet<string> excluded = baselineIncluded.ToHashSet(StringComparer.Ordinal);
        excluded.UnionWith(candidateIncluded);

        List<string> justBelowPopulation = [];
        List<string> deeperPopulation = [];
        bool seenBelow = false;
        foreach (string[] tier in baselineGroups)
        {
            bool tierIncluded = tier.All(id => baselineIncluded.Contains(id, StringComparer.Ordinal));
            bool tierExcluded = tier.All(id => !baselineIncluded.Contains(id, StringComparer.Ordinal));

            if (tierIncluded)
                continue;

            if (!tierExcluded)
                return new BelowCutoffSampling.Result(Withheld("ambiguous_cutoff_tie"), [], []);

            string[] remainder = tier.Where(id => !excluded.Contains(id)).Order(StringComparer.Ordinal).ToArray();
            if (!seenBelow)
            {
                justBelowPopulation.AddRange(remainder);
                seenBelow = true;
            }
            else
                deeperPopulation.AddRange(remainder);
        }

        return BelowCutoffSampling.DescribeBands(cohortId, request, justBelowPopulation, deeperPopulation, excluded,
            findingsById, "union_remainder_below_both_cutoffs", "first_score_tier_wholly_below_both_cutoffs",
            "remaining_score_tiers_below_both_cutoffs");
    }

    private static object Withheld(string reason) => new { status = "withheld", reason };
}
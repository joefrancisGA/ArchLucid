using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

internal static class BelowCutoffSampling
{
    internal const string JustBelowBand = "justBelowCutoff";
    internal const string DeeperBand = "deeperQueue";

    internal sealed record Request(string Seed, int JustBelowCount = 5, int DeeperCount = 5);

    public static void Validate(Request? request, ReviewCutoff? cutoff, bool historical)
    {
        if (request is null)
            return;

        if (cutoff is null)
            throw new InvalidDataException("Below-cutoff sampling requires a review cutoff.");

        if (!historical)
            throw new InvalidDataException("Below-cutoff sampling requires a profile ranking timestamp.");

        if (cutoff.Capacity < 1)
            throw new InvalidDataException("Below-cutoff sampling requires a review cutoff.");

        if (request.Seed.Length is < 8 or > 128 || request.Seed.Any(char.IsControl))
            throw new InvalidDataException("The sampling seed must be a recorded 8-128 character non-control string.");
        if (request.JustBelowCount is < 0 or > 64 || request.DeeperCount is < 0 or > 64)
            throw new InvalidDataException("Sampling band counts must be between 0 and 64.");
        if (request.JustBelowCount + request.DeeperCount < 1)
            throw new InvalidDataException("Below-cutoff sampling requires at least one requested draw.");
    }

    internal sealed record Result(object Report, Dictionary<string, string[]> SelectedByBand,
        Dictionary<string, int> PopulationCounts);

    public static Result? Describe(string cohortId, Request request, string[][] baselineGroups, string[] baselineIncluded,
        Dictionary<string, Finding> findingsById)
    {
        HashSet<string> included = baselineIncluded.ToHashSet(StringComparer.Ordinal);
        List<string> justBelowPopulation = [];
        List<string> deeperPopulation = [];
        bool seenBelow = false;
        foreach (string[] tier in baselineGroups)
        {
            bool tierIncluded = tier.All(included.Contains);
            bool tierExcluded = tier.All(id => !included.Contains(id));

            if (tierIncluded)
                continue;

            if (!tierExcluded)
                return new Result(Withheld("ambiguous_cutoff_tie"), [], []);

            if (!seenBelow)
            {
                justBelowPopulation.AddRange(tier.Order(StringComparer.Ordinal));
                seenBelow = true;
            }
            else
                deeperPopulation.AddRange(tier.Order(StringComparer.Ordinal));
        }

        return DescribeBands(cohortId, request, justBelowPopulation, deeperPopulation, included, findingsById,
            "baseline_below_cutoff", "first_score_tier_wholly_below_baseline_cutoff",
            "remaining_score_tiers_below_baseline_cutoff");
    }

    internal static Result DescribeBands(string cohortId, Request request, List<string> justBelowPopulation,
        List<string> deeperPopulation, HashSet<string> forbiddenIds, Dictionary<string, Finding> findingsById,
        string mode, string justBelowDefinition, string deeperDefinition)
    {
        Dictionary<string, string[]> populations = new(StringComparer.Ordinal)
        {
            [JustBelowBand] = justBelowPopulation.ToArray(),
            [DeeperBand] = deeperPopulation.ToArray(),
        };
        Dictionary<string, int> requested = new(StringComparer.Ordinal)
        {
            [JustBelowBand] = request.JustBelowCount,
            [DeeperBand] = request.DeeperCount,
        };

        Dictionary<string, string[]> selected = new(StringComparer.Ordinal);
        Dictionary<string, object> shortfalls = new(StringComparer.Ordinal);
        Dictionary<string, decimal> selectionProbabilities = new(StringComparer.Ordinal);
        foreach (KeyValuePair<string, int> band in requested)
        {
            string[] population = populations[band.Key];
            int draw = Math.Min(band.Value, population.Length);
            if (draw < band.Value)
                shortfalls[band.Key] = new { requested = band.Value, available = population.Length, shortfall = band.Value - draw };

            selected[band.Key] = DrawWithoutReplacement(request.Seed, band.Key, population, draw);
            if (population.Length > 0)
                selectionProbabilities[band.Key] = draw / (decimal)population.Length;
        }

        string[] selectedIds = selected.Values.SelectMany(ids => ids).Order(StringComparer.Ordinal).ToArray();
        HashSet<string> selectedSet = selectedIds.ToHashSet(StringComparer.Ordinal);
        if (selectedIds.Any(forbiddenIds.Contains))
            return new Result(Withheld("selected_above_cutoff"), [], []);

        if (selectedSet.Count != selectedIds.Length)
            return new Result(Withheld("duplicate_selection"), [], []);

        object report = new
        {
            status = "compared",
            mode,
            auditManifest = new
            {
                cohortId,
                seed = request.Seed,
                bands = new[]
                {
                    new { id = JustBelowBand, definition = justBelowDefinition, requested = request.JustBelowCount },
                    new { id = DeeperBand, definition = deeperDefinition, requested = request.DeeperCount },
                },
                populationCounts = populations.ToDictionary(item => item.Key, item => item.Value.Length, StringComparer.Ordinal),
                selectionProbabilities = selectionProbabilities.ToDictionary(item => item.Key, item => item.Value, StringComparer.Ordinal),
                selectedIds = selected.ToDictionary(item => item.Key, item => item.Value, StringComparer.Ordinal),
                shortfalls = shortfalls.Count == 0 ? null : shortfalls,
            },
            reviewerPacket = new
            {
                cases = selectedIds.Select(id => new { caseId = id, evidence = ScopedEvidence(findingsById[id]) }).ToArray(),
            },
            bandOutcomes = BandOutcomes(selected, findingsById),
        };
        Dictionary<string, int> populationCounts = populations.ToDictionary(item => item.Key, item => item.Value.Length,
            StringComparer.Ordinal);
        return new Result(report, selected, populationCounts);
    }

    public static object WithheldBecauseBaselineCutoffAmbiguous() => Withheld("ambiguous_baseline_cutoff_tie");

    public static object BandOutcomes(Dictionary<string, string[]> selected, Dictionary<string, Finding> findingsById) =>
        selected.ToDictionary(item => item.Key,
            item => CountBand(item.Value.Select(id => findingsById[id]).ToArray()), StringComparer.Ordinal);

    private static object CountBand(Finding[] findings)
    {
        int reviewed = findings.Count(finding => finding.ReviewPriority.HasValue);
        int missed = findings.Count(finding => finding.ReviewPriority == true);
        return new { selected = findings.Length, reviewed, missedPriorities = missed };
    }

    internal static object ScopedEvidence(Finding finding) => new
    {
        severity = finding.Severity,
        exposure = finding.Exposure,
        exploitability = finding.Exploitability,
        businessCriticality = finding.BusinessCriticality,
        blastRadius = finding.BlastRadius,
        automation = finding.Automation,
        rollbackDefined = finding.RollbackDefined,
        verifiedCompensatingControls = finding.VerifiedCompensatingControls,
        metadata = (finding.Metadata ?? []).OrderBy(item => item.Key, StringComparer.OrdinalIgnoreCase)
            .Select(item => new { key = item.Key, value = item.Value }).ToArray(),
        reachability = finding.Reachability,
        reachabilityEvidenceRef = finding.ReachabilityEvidenceRef,
        hasActiveException = finding.HasActiveException,
        legacyCompensatingControlsPresent = finding.LegacyCompensatingControlsPresent,
    };

    private static string[] DrawWithoutReplacement(string seed, string band, string[] population, int count)
    {
        if (count == 0)
            return [];

        return population.Select(id => (Id: id, Rank: SelectionRank(seed, band, id)))
            .OrderBy(item => item.Rank, StringComparer.Ordinal).ThenBy(item => item.Id, StringComparer.Ordinal)
            .Take(count).Select(item => item.Id).ToArray();
    }

    private static string SelectionRank(string seed, string band, string id)
    {
        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes($"{seed}\n{band}\n{id}"));
        return Convert.ToHexStringLower(hash);
    }

    private static object Withheld(string reason) => new { status = "withheld", reason };
}
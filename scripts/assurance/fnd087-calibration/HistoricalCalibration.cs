using System.Globalization;

internal static class HistoricalCalibration
{
    private static readonly string[] UtcFormats =
        ["yyyy-MM-dd'T'HH:mm:ss'Z'", "yyyy-MM-dd'T'HH:mm:ss.FFFFFFF'Z'"];

    internal sealed record Projection(Finding[]? Findings, EvidenceReport Report);
    internal sealed record EvidenceReport(DateTimeOffset RankedAt, IReadOnlyList<Withheld> WithheldInputs,
        IReadOnlyList<ReachabilityOutcome> LaterReachabilityOutcomes);
    internal sealed record Withheld(string Id, string Field, string Reason);
    internal sealed record ReachabilityOutcome(string Id, string Reachability);

    public static DateTimeOffset? ParseTimestamp(string? value)
    {
        if (value is null)
            return null;
        if (value.Length is < 20 or > 28 || !DateTimeOffset.TryParseExact(value, UtcFormats,
                CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var timestamp))
            throw new InvalidDataException("Historical timestamps must be ISO 8601 UTC instants ending in Z.");
        return timestamp;
    }

    public static void ValidateTiming(Finding finding, bool historical)
    {
        var snapshot = ParseTimestamp(finding.ScoringSnapshotAvailableAt);
        var exposure = ParseTimestamp(finding.ExposureAvailableAt);
        var observed = ParseTimestamp(finding.ReachabilityObservedAt);
        var available = ParseTimestamp(finding.ReachabilityAvailableAt);
        if (!historical && (snapshot.HasValue || exposure.HasValue || observed.HasValue || available.HasValue))
            throw new InvalidDataException("Historical availability fields require a profile ranking timestamp.");
        if (observed > available)
            throw new InvalidDataException("Reachability cannot be available before it was observed.");
    }

    // Admit only the pinned point-in-time inputs before either evaluator sees the cohort.
    public static Projection? Assemble(Profile profile)
    {
        if (ParseTimestamp(profile.RankedAt) is not { } cutoff)
            return null;

        List<Finding> findings = [];
        List<Withheld> withheld = [];
        List<ReachabilityOutcome> laterOutcomes = [];
        bool completePopulation = true;

        foreach (var finding in profile.Findings.OrderBy(finding => finding.Id, StringComparer.Ordinal))
        {
            if (UnavailableReason(ParseTimestamp(finding.ScoringSnapshotAvailableAt), cutoff) is { } snapshotGap)
            {
                completePopulation = false;
                withheld.Add(new(finding.Id, "scoring_snapshot", snapshotGap));
            }

            var exposure = finding.Exposure;
            if (exposure is not null &&
                UnavailableReason(ParseTimestamp(finding.ExposureAvailableAt), cutoff) is { } exposureGap)
            {
                withheld.Add(new(finding.Id, "exposure", exposureGap));
                exposure = null;
            }

            string? reachability = null;
            if (finding is { Reachability: "verified_reachable", ReachabilityEvidenceRef: not null })
            {
                var observed = ParseTimestamp(finding.ReachabilityObservedAt);
                var available = ParseTimestamp(finding.ReachabilityAvailableAt);
                var gap = !observed.HasValue ? "observation_unknown" : UnavailableReason(available, cutoff);
                if (gap is null)
                    reachability = finding.Reachability;
                else
                {
                    withheld.Add(new(finding.Id, "reachability", gap));
                    if (gap == "after_cutoff")
                        laterOutcomes.Add(new(finding.Id, finding.Reachability));
                }
            }

            findings.Add(finding with
            {
                Exposure = exposure,
                Reachability = reachability,
                ReachabilityEvidenceRef = reachability is null ? null : finding.ReachabilityEvidenceRef,
            });
        }

        // Omitting a whole finding would silently change the population at the review cutoff.
        return new(completePopulation ? findings.ToArray() : null, new(cutoff, withheld, laterOutcomes));
    }

    private static string? UnavailableReason(DateTimeOffset? available, DateTimeOffset cutoff) =>
        !available.HasValue ? "availability_unknown" : available > cutoff ? "after_cutoff" : null;
}

internal static class PriorityRateEstimation
{
    internal sealed record BandFrame(int PopulationCount, int DrawnCount, int ReviewedPriorities, bool Usable);

    internal sealed record Estimate(decimal? Point, decimal? LowerBound, decimal? UpperBound, string Status, string? Note);

    public static Estimate FromUnionAndBands(int queueSize, string[] unionTopK, Dictionary<string, Finding> findingsById,
        Dictionary<string, PriorityRateEstimation.BandFrame> bands)
    {
        if (queueSize < 1)
            return new(null, null, null, "withheld", "invalid_queue_size");

        int unionLabeled = 0;
        int unionPriorities = 0;
        bool unionComplete = true;
        foreach (string id in unionTopK.Distinct(StringComparer.Ordinal))
        {
            if (!findingsById[id].ReviewPriority.HasValue)
            {
                unionComplete = false;
                continue;
            }

            unionLabeled++;
            if (findingsById[id].ReviewPriority == true)
                unionPriorities++;
        }

        if (!unionComplete)
            return new(null, null, null, "withheld", "union_top_k_not_fully_adjudicated");

        decimal estimatedTotal = unionPriorities;
        List<string> notes = [];
        foreach (KeyValuePair<string, BandFrame> item in bands.OrderBy(entry => entry.Key, StringComparer.Ordinal))
        {
            BandFrame band = item.Value;
            if (band.PopulationCount == 0)
                continue;

            if (!band.Usable)
            {
                notes.Add($"band_{item.Key}_unsampled");
                continue;
            }

            if (band.DrawnCount < 1)
                return new(null, null, null, "inconclusive", $"nonempty_band_{item.Key}_without_usable_sample");

            int bandReviewed = band.DrawnCount;
            if (band.PopulationCount > band.DrawnCount)
                estimatedTotal += band.ReviewedPriorities / (decimal)band.DrawnCount * band.PopulationCount;
            else
                estimatedTotal += band.ReviewedPriorities;
        }

        if (notes.Count > 0)
            return new(null, null, null, "inconclusive", string.Join(",", notes));

        decimal point = estimatedTotal / queueSize;
        return new(point, null, null, "compared", null);
    }

    public static Estimate ShareCapturedAtK(int prioritiesAtK, Estimate overallPrioritiesEstimate, int queueSize)
    {
        if (overallPrioritiesEstimate.Status != "compared" || !overallPrioritiesEstimate.Point.HasValue)
            return new(null, null, null, overallPrioritiesEstimate.Status, overallPrioritiesEstimate.Note);

        decimal estimatedTotal = overallPrioritiesEstimate.Point.Value * queueSize;
        if (estimatedTotal <= 0m)
            return new(0m, null, null, "compared", "estimated_zero_priorities");

        decimal share = prioritiesAtK / estimatedTotal;
        if (share > 1m)
            return new(null, null, null, "inconclusive", "captured_exceeds_estimated_total");

        return new(share, null, null, "compared", null);
    }

    public static BandFrame DescribeBand(string[] selectedIds, Dictionary<string, Finding> findingsById, int populationCount)
    {
        if (populationCount == 0)
            return new(0, 0, 0, true);

        if (selectedIds.Length == 0)
            return new(populationCount, 0, 0, false);

        int reviewed = selectedIds.Count(id => findingsById[id].ReviewPriority.HasValue);
        if (reviewed != selectedIds.Length)
            return new(populationCount, selectedIds.Length, 0, false);

        int priorities = selectedIds.Count(id => findingsById[id].ReviewPriority == true);
        return new(populationCount, selectedIds.Length, priorities, true);
    }
}
internal static class DualWindowReplay
{
    internal sealed record Config(int Capacity, Dictionary<string, decimal> BaselineWeightOverrides,
        Dictionary<string, decimal> CandidateWeightOverrides, BelowCutoffSampling.Request UnionRemainderSampling,
        ReplayWindow[] Windows, decimal? VerifiedReachabilitySensitivityBonus = null);

    internal sealed record ReplayWindow(string Id, string RankedAt, Finding[] Findings);

    private static void ValidateUnionSampling(BelowCutoffSampling.Request request)
    {
        if (request.Seed.Length is < 8 or > 128 || request.Seed.Any(char.IsControl))
            throw new InvalidDataException("The sampling seed must be a recorded 8-128 character non-control string.");
        if (request.JustBelowCount is < 0 or > 64 || request.DeeperCount is < 0 or > 64)
            throw new InvalidDataException("Sampling band counts must be between 0 and 64.");
    }

    public static void Validate(Config? config, string evidenceClass)
    {
        if (config is null)
            return;

        if (evidenceClass is not "reviewed-export")
            throw new InvalidDataException("Dual-window replay requires reviewed-export evidence.");

        if (config.Capacity < 1 || config.BaselineWeightOverrides.Count > 32 || config.CandidateWeightOverrides.Count > 32)
            throw new InvalidDataException("Invalid dual-window replay capacity or weight profile size.");

        if (config.Windows is not [_, _])
            throw new InvalidDataException("Dual-window replay requires exactly two windows.");

        HashSet<string> windowIds = new(StringComparer.Ordinal);
        foreach (ReplayWindow window in config.Windows)
        {
            if (window is null || !Calibration.IsToken(window.Id) || !windowIds.Add(window.Id) ||
                window.Findings.Length is < 1 or > 256 || HistoricalCalibration.ParseTimestamp(window.RankedAt) is null)
                throw new InvalidDataException("Invalid dual-window replay window.");

            if (config.Capacity > window.Findings.Length)
                throw new InvalidDataException("Dual-window replay capacity exceeds a window queue size.");
        }

        ValidateUnionSampling(config.UnionRemainderSampling);
    }

    public static object Run(string cohortId, Config config)
    {
        var baselineWeights = Calibration.ResolveWeights(config.BaselineWeightOverrides, out var baselineBlockers);
        if (baselineBlockers.Count > 0)
            return new { status = "unsupported_weight_profile", blockers = baselineBlockers.ToArray() };

        var candidateWeights = Calibration.ResolveWeights(config.CandidateWeightOverrides, out var candidateBlockers);
        object[] windowReports = config.Windows.OrderBy(window => window.Id, StringComparer.Ordinal)
            .Select(window => AnalyzeWindow(cohortId, config, window, baselineWeights, candidateWeights, candidateBlockers))
            .ToArray();

        return new
        {
            status = "compared",
            capacity = config.Capacity,
            windows = windowReports,
            acrossWindowComparison = CompareAcross(windowReports),
            interpretation = new
            {
                withinWindow = "tests_ranker_pair_on_the_same_eligible_findings",
                acrossWindow = "tests_whether_overall_priority_rate_changed",
                note = "both_dimensions_may_change; do_not_force_a_single_cause",
            },
        };
    }

    private static object AnalyzeWindow(string cohortId, Config config, ReplayWindow window,
        Dictionary<ArchLucid.Core.InfraEvidence.RemediationRiskFactor, decimal> baselineWeights,
        Dictionary<ArchLucid.Core.InfraEvidence.RemediationRiskFactor, decimal> candidateWeights,
        SortedSet<string> candidateBlockers)
    {
        var profile = new Profile(window.Id, config.BaselineWeightOverrides, window.Findings,
            new ReviewCutoff(config.Capacity, config.CandidateWeightOverrides, config.VerifiedReachabilitySensitivityBonus, null),
            window.RankedAt);
        var historical = HistoricalCalibration.Assemble(profile);
        if (historical is { Findings: null })
        {
            return new
            {
                window.Id,
                queueSize = window.Findings.Length,
                capacity = config.Capacity,
                status = "historical_snapshot_unavailable",
                historicalEvidence = historical.Report,
            };
        }

        Finding[] findings = historical?.Findings ?? window.Findings;
        var rows = CutoffComparison.ScoreFindings(findings, baselineWeights, candidateBlockers.Count == 0 ? candidateWeights : null);
        string[][] legacyGroups = RankingTiers.Group(rows, row => row.Legacy);
        var cutoff = CutoffComparison.Describe(cohortId, rows, legacyGroups, config.Capacity, baselineWeights,
            candidateWeights, candidateBlockers, config.VerifiedReachabilitySensitivityBonus, profile, historical?.Report);

        if (cutoff.Status == "unsupported_candidate_weight_profile")
        {
            return new
            {
                window.Id,
                queueSize = findings.Length,
                capacity = config.Capacity,
                status = cutoff.Status,
                blockers = candidateBlockers.ToArray(),
            };
        }

        if (cutoff.Status == "interaction_requires_matched_weights")
        {
            return new
            {
                window.Id,
                queueSize = findings.Length,
                capacity = config.Capacity,
                status = cutoff.Status,
            };
        }

        if (cutoff.Status == "ambiguous_cutoff_tie")
        {
            return new
            {
                window.Id,
                queueSize = findings.Length,
                capacity = config.Capacity,
                status = cutoff.Status,
                baselineBoundaryTie = cutoff.BaselineBoundaryTie,
                candidateBoundaryTie = cutoff.CandidateBoundaryTie,
                unionRemainderSampling = BuildRemainderReport(cohortId, config, cutoff, null),
            };
        }

        var findingsById = findings.ToDictionary(finding => finding.Id, StringComparer.Ordinal);
        string[] unionTopK = cutoff.BaselineIncluded.Union(cutoff.CandidateIncluded, StringComparer.Ordinal)
            .Order(StringComparer.Ordinal).ToArray();
        BelowCutoffSampling.Result? remainder = UnionRemainderSampling.Describe(cohortId, config.UnionRemainderSampling,
            cutoff.BaselineGroups, cutoff.BaselineIncluded, cutoff.CandidateIncluded, findingsById);
        object blindedReview = BuildBlindedReview(unionTopK, remainder, findingsById);

        var bands = BuildBandFrames(remainder, findingsById);
        var priorityEstimate = PriorityRateEstimation.FromUnionAndBands(findings.Length, unionTopK, findingsById, bands);

        return new
        {
            window.Id,
            queueSize = findings.Length,
            capacity = config.Capacity,
            capacityShareOfQueue = config.Capacity / (decimal)findings.Length,
            status = "compared",
            historicalEvidence = historical?.Report,
            cells = new
            {
                baseline = DescribeCell(cutoff.BaselineIncluded, isCandidate: false, cutoff, findingsById, priorityEstimate,
                    findings.Length),
                candidate = DescribeCell(cutoff.CandidateIncluded, isCandidate: true, cutoff, findingsById, priorityEstimate,
                    findings.Length),
            },
            withinWindowComparison = DescribeWithinWindow(cutoff),
            blindedReview,
            unionRemainderSampling = remainder?.Report,
            priorityRateEstimate = priorityEstimate,
        };
    }

    private static object DescribeCell(string[] included, bool isCandidate, CutoffComparison.Result cutoff,
        Dictionary<string, Finding> findingsById, PriorityRateEstimation.Estimate priorityEstimate, int queueSize)
    {
        int labeled = included.Count(id => findingsById[id].ReviewPriority.HasValue);
        int? priorities = isCandidate ? cutoff.CandidateReviewPriorities : cutoff.BaselineReviewPriorities;

        object topKYield = priorities is null
            ? cutoff.TopKCoverageGap ?? new { status = "gap", reason = "top_k_not_fully_adjudicated" }
            : new { reviewedPrioritiesAtK = priorities, denominator = cutoff.Capacity, yield = priorities / (decimal)cutoff.Capacity };

        PriorityRateEstimation.Estimate shareAtK = priorities.HasValue
            ? PriorityRateEstimation.ShareCapturedAtK(priorities.Value, priorityEstimate, queueSize)
            : new PriorityRateEstimation.Estimate(null, null, null, "withheld", "top_k_not_fully_adjudicated");

        return new
        {
            topKSize = included.Length,
            reviewCoverage = new { labeled, capacity = cutoff.Capacity, gap = cutoff.Capacity - labeled },
            topKYield,
            shareOfEstimatedGenuinePrioritiesCapturedAtK = shareAtK,
        };
    }

    private static object DescribeWithinWindow(CutoffComparison.Result cutoff)
    {
        if (cutoff.BaselineReviewPriorities is null || cutoff.CandidateReviewPriorities is null)
        {
            return new
            {
                status = "withheld",
                reason = "top_k_not_fully_adjudicated",
                topKCoverageGap = cutoff.TopKCoverageGap,
            };
        }

        HashSet<string> baselineSet = cutoff.BaselineIncluded.ToHashSet(StringComparer.Ordinal);
        HashSet<string> candidateSet = cutoff.CandidateIncluded.ToHashSet(StringComparer.Ordinal);
        string[] gained = candidateSet.Except(baselineSet, StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray();
        string[] displaced = baselineSet.Except(candidateSet, StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray();
        var rows = cutoff.RowsById;
        return new
        {
            status = "compared",
            reviewedPriorityDifference = cutoff.CandidateReviewPriorities - cutoff.BaselineReviewPriorities,
            reviewedPrioritiesGained = gained.Where(id => rows[id].Finding.ReviewPriority == true)
                .Select(id => new { id, reviewPriority = true }).ToArray(),
            reviewedPrioritiesDisplaced = displaced.Where(id => rows[id].Finding.ReviewPriority == true)
                .Select(id => new { id, reviewPriority = true }).ToArray(),
            displaced = cutoff.Displaced,
            entered = cutoff.Entered,
            missDiagnostics = cutoff.MissDiagnostics,
        };
    }

    private static object BuildBlindedReview(string[] unionTopK, BelowCutoffSampling.Result? remainder,
        Dictionary<string, Finding> findingsById)
    {
        string[] remainderIds = remainder?.SelectedByBand.Values.SelectMany(ids => ids).Order(StringComparer.Ordinal).ToArray() ?? [];
        HashSet<string> union = unionTopK.ToHashSet(StringComparer.Ordinal);

        if (remainderIds.Any(union.Contains))
            return new { status = "withheld", reason = "remainder_overlaps_union_top_k" };

        string[] blindedIds = union.Union(remainderIds, StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray();
        return new
        {
            status = "compared",
            auditManifest = new
            {
                unionTopKCount = unionTopK.Length,
                unionTopKSelectionProbability = 1m,
                remainderSampleCount = remainderIds.Length,
                remainderAudit = remainder is null ? null : ExtractAudit(remainder.Report),
                blindedCaseCount = blindedIds.Length,
            },
            reviewerPacket = new
            {
                cases = blindedIds.Select(id => new { caseId = id, evidence = BelowCutoffSampling.ScopedEvidence(findingsById[id]) })
                    .ToArray(),
            },
        };
    }

    private static object? ExtractAudit(object report)
    {
        if (report is not System.Text.Json.JsonElement element || element.ValueKind != System.Text.Json.JsonValueKind.Object)
            return report;

        if (element.TryGetProperty("auditManifest", out var manifest))
            return manifest;

        return report;
    }

    private static object? BuildRemainderReport(string cohortId, Config config, CutoffComparison.Result cutoff,
        BelowCutoffSampling.Result? existing)
    {
        if (existing is not null)
            return existing.Report;

        if (cutoff.BaselineIncluded.Length == 0 && cutoff.CandidateIncluded.Length == 0)
            return BelowCutoffSampling.WithheldBecauseBaselineCutoffAmbiguous();

        var findingsById = cutoff.RowsById.ToDictionary(item => item.Key, item => item.Value.Finding, StringComparer.Ordinal);
        return UnionRemainderSampling.Describe(cohortId, config.UnionRemainderSampling, cutoff.BaselineGroups,
            cutoff.BaselineIncluded, cutoff.CandidateIncluded, findingsById)?.Report;
    }

    private static Dictionary<string, PriorityRateEstimation.BandFrame> BuildBandFrames(BelowCutoffSampling.Result? remainder,
        Dictionary<string, Finding> findingsById)
    {
        Dictionary<string, PriorityRateEstimation.BandFrame> bands = new(StringComparer.Ordinal);
        if (remainder is null)
            return bands;

        foreach (KeyValuePair<string, string[]> item in remainder.SelectedByBand)
        {
            int population = remainder.PopulationCounts.TryGetValue(item.Key, out int count) ? count : item.Value.Length;
            bands[item.Key] = PriorityRateEstimation.DescribeBand(item.Value, findingsById, population);
        }

        return bands;
    }

    private static object CompareAcross(object[] windowReports)
    {
        string payload = System.Text.Json.JsonSerializer.Serialize(windowReports);
        using var document = System.Text.Json.JsonDocument.Parse(payload);
        if (document.RootElement.GetArrayLength() != 2)
            return new { status = "withheld", reason = "expected_two_windows" };

        System.Text.Json.JsonElement before = document.RootElement[0];
        System.Text.Json.JsonElement after = document.RootElement[1];
        if (before.GetProperty("status").GetString() != "compared" || after.GetProperty("status").GetString() != "compared")
            return new { status = "inconclusive", reason = "one_or_more_windows_not_compared" };

        return new
        {
            status = "compared",
            baseline = CompareSideJson(before, after, "baseline"),
            candidate = CompareSideJson(before, after, "candidate"),
            priorityRate = new
            {
                before = ReadEstimate(before, "priorityRateEstimate"),
                after = ReadEstimate(after, "priorityRateEstimate"),
            },
            note = "queue_size_mix_or_sample_uncertainty_may_make_share_comparisons_inconclusive",
        };
    }

    private static object CompareSideJson(System.Text.Json.JsonElement before, System.Text.Json.JsonElement after, string cell)
    {
        System.Text.Json.JsonElement beforeCell = before.GetProperty("cells").GetProperty(cell);
        System.Text.Json.JsonElement afterCell = after.GetProperty("cells").GetProperty(cell);
        return new
        {
            beforeShareCapturedAtK = ReadEstimate(beforeCell, "shareOfEstimatedGenuinePrioritiesCapturedAtK"),
            afterShareCapturedAtK = ReadEstimate(afterCell, "shareOfEstimatedGenuinePrioritiesCapturedAtK"),
            queueSizeChange = after.GetProperty("queueSize").GetInt32() - before.GetProperty("queueSize").GetInt32(),
        };
    }

    private static object? ReadEstimate(System.Text.Json.JsonElement parent, string name)
    {
        if (!parent.TryGetProperty(name, out var value))
            return null;

        return System.Text.Json.JsonSerializer.Deserialize<object>(value.GetRawText());
    }

}
using ArchLucid.Application.InfraEvidence.RemediationPrioritization;
using ArchLucid.Core.InfraEvidence;

internal static class CutoffComparison
{
    internal sealed record Row(Finding Finding, decimal Legacy, RemediationRiskAdvisoryReport Advisory, decimal? Candidate);

    internal sealed record Result(string Status, int Capacity, string[] BaselineIncluded, string[] CandidateIncluded,
        string[] BaselineBoundaryTie, string[] CandidateBoundaryTie, string[][] BaselineGroups, Dictionary<string, Row> RowsById,
        int? BaselineReviewPriorities, int? CandidateReviewPriorities, object? TopKCoverageGap,
        object[] Displaced, object[] Entered, object? InteractionExperiment, object? MissDiagnostics,
        Dictionary<RemediationRiskFactor, decimal>? CandidateEffectiveWeights, SortedSet<string>? CandidateBlockers);

    public static Result Describe(string cohortId, Row[] rows, string[][] legacyGroups, int capacity,
        Dictionary<RemediationRiskFactor, decimal> baselineWeights, Dictionary<RemediationRiskFactor, decimal> candidateWeights,
        SortedSet<string> candidateBlockers, decimal? verifiedReachabilitySensitivityBonus, Profile profile,
        HistoricalCalibration.EvidenceReport? historical)
    {
        if (candidateBlockers.Count > 0)
            return new("unsupported_candidate_weight_profile", capacity, [], [], [], [], legacyGroups,
                rows.ToDictionary(row => row.Finding.Id, row => row, StringComparer.Ordinal), null, null, null, [], [],
                null, null, null, candidateBlockers);

        if (verifiedReachabilitySensitivityBonus.HasValue && rows.Length > 0 &&
            !rows[0].Advisory.EffectiveWeights.All(weight => candidateWeights[weight.Key] == weight.Value))
            return new("interaction_requires_matched_weights", capacity, [], [], [], [], legacyGroups,
                rows.ToDictionary(row => row.Finding.Id, row => row, StringComparer.Ordinal), null, null, null, [], [],
                null, null, null, candidateBlockers);

        Dictionary<string, InteractionAdjustment>? adjustments = BuildInteractionAdjustments(rows, verifiedReachabilitySensitivityBonus);
        object? interactionExperiment = adjustments is null ? null : new
        {
            configuredBonus = verifiedReachabilitySensitivityBonus,
            adjustments = adjustments.Values.OrderBy(row => row.Id, StringComparer.Ordinal).ToArray(),
        };

        var baseline = CutoffSelection.Select(legacyGroups, capacity);
        var candidate = CutoffSelection.Select(RankingTiers.Group(rows, row =>
            adjustments is not null && adjustments.TryGetValue(row.Finding.Id, out var adjustment)
                ? adjustment.ScoreAfter : row.Candidate), capacity);

        if (baseline.BoundaryTie.Length > 0 || candidate.BoundaryTie.Length > 0)
            return new("ambiguous_cutoff_tie", capacity, baseline.Included, candidate.Included, baseline.BoundaryTie,
                candidate.BoundaryTie, legacyGroups, rows.ToDictionary(row => row.Finding.Id, row => row, StringComparer.Ordinal),
                null, null, null, [], [], interactionExperiment, null, candidateWeights, candidateBlockers);

        Dictionary<string, Row> findings = rows.ToDictionary(row => row.Finding.Id, row => row, StringComparer.Ordinal);
        int? baselineReviewPriorities = CountReviewPriorities(findings, baseline.Included);
        int? candidateReviewPriorities = CountReviewPriorities(findings, candidate.Included);
        object? topKCoverageGap = baselineReviewPriorities is null || candidateReviewPriorities is null
            ? new
            {
                baselineTopKUnlabeled = baseline.Included.Count(id => !findings[id].Finding.ReviewPriority.HasValue),
                candidateTopKUnlabeled = candidate.Included.Count(id => !findings[id].Finding.ReviewPriority.HasValue),
            }
            : null;

        object? missDiagnostics = historical is null ? null : HistoricalCalibration.DescribeRankingMisses(profile, historical,
            rows.Select(row => (row.Finding, RecordedPositiveExposure: row.Advisory.Urgency.Factors.Any(factor =>
                factor.Factor == RemediationRiskFactor.InternetExposure &&
                factor.Evidence == RemediationAdvisoryEvidence.Recorded && factor.NormalizedValue > 0m))),
            baseline.Included, candidate.Included);

        return new("compared", capacity, baseline.Included, candidate.Included, [], [], legacyGroups, findings,
            baselineReviewPriorities, candidateReviewPriorities, topKCoverageGap,
            baseline.Included.Except(candidate.Included, StringComparer.Ordinal).Select(id => DescribeMovement(findings[id])).ToArray(),
            candidate.Included.Except(baseline.Included, StringComparer.Ordinal).Select(id => DescribeMovement(findings[id])).ToArray(),
            interactionExperiment, missDiagnostics, candidateWeights, candidateBlockers);
    }

    public static Row[] ScoreFindings(Finding[] findings, Dictionary<RemediationRiskFactor, decimal> baselineWeights,
        Dictionary<RemediationRiskFactor, decimal>? candidateWeights) =>
        findings.OrderBy(finding => finding.Id, StringComparer.Ordinal)
            .Select(finding => RankingScoring.Score(finding, baselineWeights, candidateWeights)).ToArray();

    private static Dictionary<string, InteractionAdjustment>? BuildInteractionAdjustments(Row[] rows, decimal? bonus)
    {
        if (!bonus.HasValue)
            return null;

        return rows.Where(row => row.Finding.Reachability == "verified_reachable" &&
                row.Advisory.Urgency.Factors.Any(factor => factor.Factor == RemediationRiskFactor.DataSensitivity &&
                    factor.Evidence == RemediationAdvisoryEvidence.Recorded && factor.NormalizedValue >= 0.85m))
            .Select(row =>
            {
                decimal before = row.Candidate!.Value;
                decimal after = Math.Min(1m, before + bonus.Value);
                return new InteractionAdjustment(row.Finding.Id, before, after, after - before);
            }).ToDictionary(row => row.Id, StringComparer.Ordinal);
    }

    private static int? CountReviewPriorities(Dictionary<string, Row> findings, string[] ids) =>
        ids.All(id => findings[id].Finding.ReviewPriority.HasValue)
            ? ids.Count(id => findings[id].Finding.ReviewPriority == true)
            : null;

    private static object DescribeMovement(Row row) => new
    {
        id = row.Finding.Id,
        reachability = row.Finding is { Reachability: "verified_reachable", ReachabilityEvidenceRef: not null }
            ? "verified_reachable" : "unknown",
    };

    private sealed record InteractionAdjustment(string Id, decimal ScoreBefore, decimal ScoreAfter, decimal AppliedBonus);
}
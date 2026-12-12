using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;

using ArchLucid.Application.InfraEvidence.RemediationPrioritization;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Persistence.InfraEvidence;

const int MaxInputBytes = 1_048_576;
if (args is not [var path, "--sha256", var pin] || pin.Length != 64 || !pin.All(char.IsAsciiHexDigit))
{
    Console.Error.WriteLine("Usage: RemediationRankingCalibration <cohort.json> --sha256 <approved file digest>");
    return 2;
}

try
{
    using FileStream stream = File.OpenRead(path);
    if (stream.Length is <= 0 or > MaxInputBytes)
        throw new InvalidDataException("The cohort file must be nonempty and at most 1 MiB.");

    byte[] bytes = new byte[checked((int)stream.Length)];
    stream.ReadExactly(bytes);
    if (stream.ReadByte() != -1)
        throw new InvalidDataException("The cohort file changed during the read.");

    string digest = Convert.ToHexStringLower(SHA256.HashData(bytes));
    if (!string.Equals(digest, pin, StringComparison.OrdinalIgnoreCase))
        throw new InvalidDataException("The cohort digest does not match the supplied pin.");

    JsonSerializerOptions json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectRequiredConstructorParameters = true,
        RespectNullableAnnotations = true,
        AllowDuplicateProperties = false,
        MaxDepth = 16,
        WriteIndented = true,
    };
    var cohort = JsonSerializer.Deserialize<Cohort>(bytes, json)
        ?? throw new InvalidDataException("The cohort must be a JSON object.");
    Calibration.Validate(cohort);
    var profiles = cohort.Profiles.OrderBy(profile => profile.Id, StringComparer.Ordinal)
        .Select(profile => Calibration.Compare(cohort.CohortId, profile)).ToArray();
    object? dualWindowReplay = cohort.DualWindowReplay is null ? null : DualWindowReplay.Run(cohort.CohortId, cohort.DualWindowReplay);
    Console.WriteLine(JsonSerializer.Serialize(new
    {
        schemaVersion = 1, cohort.CohortId, cohort.EvidenceClass, cohortSha256 = digest,
        legacyRule = RemediationPrioritizationConstants.RuleVersion,
        advisoryRule = RemediationRiskScoreEvaluator.AdvisoryRuleVersion,
        activationAuthorized = false, profiles, dualWindowReplay,
    }, json));
    return 0;
}
catch (InvalidDataException error)
{
    Console.Error.WriteLine(error.Message);
    return 2;
}
catch (JsonException)
{
    // Deliberately omit parser paths, unknown property names and input values.
    Console.Error.WriteLine("The cohort does not match the required JSON contract.");
    return 2;
}
catch (Exception error) when (error is IOException or UnauthorizedAccessException)
{
    Console.Error.WriteLine("Could not read the local cohort file.");
    return 2;
}

internal sealed record Cohort(int SchemaVersion, string CohortId, string EvidenceClass, Profile[] Profiles,
    DualWindowReplay.Config? DualWindowReplay = null);
internal sealed record Profile(string Id, Dictionary<string, decimal> WeightOverrides, Finding[] Findings,
    ReviewCutoff? ReviewCutoff = null, string? RankedAt = null);
internal sealed record ReviewCutoff(int Capacity, Dictionary<string, decimal> CandidateWeightOverrides,
    decimal? VerifiedReachabilitySensitivityBonus = null, BelowCutoffSampling.Request? BelowCutoffSampling = null);
internal sealed record Finding(string Id, bool HasActiveException, bool LegacyCompensatingControlsPresent,
    string? Severity = null, string? Exposure = null, string? Exploitability = null, string? BusinessCriticality = null,
    string? BlastRadius = null, string? Automation = null, bool? RollbackDefined = null,
    bool? VerifiedCompensatingControls = null, Metadata[]? Metadata = null, string? Reachability = null,
    string? ReachabilityEvidenceRef = null, bool? ReviewPriority = null,
    string? ScoringSnapshotAvailableAt = null, string? ExposureAvailableAt = null,
    string? ReachabilityObservedAt = null, string? ReachabilityAvailableAt = null,
    bool? ReachabilityDecisive = null, bool? RankerExposureTraceComplete = null,
    string? RankerExposureEvidenceRef = null);
internal sealed record Metadata(string Key, string? Value);

internal static class Calibration
{
    private static readonly Dictionary<string, RemediationRiskFactor> Factors = Enum.GetValues<RemediationRiskFactor>()
        .ToDictionary(value => value.ToString(), StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<string, RemediationAutomationLevel> Automation = Enum.GetValues<RemediationAutomationLevel>()
        .ToDictionary(value => value.ToString(), StringComparer.OrdinalIgnoreCase);
    private static readonly HashSet<string> MetadataKeys = new(StringComparer.OrdinalIgnoreCase)
    {
        "knownExploitation", "known_exploitation", "identityControlPlaneImpact", "identity_control_plane_impact",
        "dataSensitivity", "data_sensitivity",
    };

    public static void Validate(Cohort cohort)
    {
        if (cohort.SchemaVersion != 1 || !IsToken(cohort.CohortId) ||
            cohort.EvidenceClass is not ("synthetic" or "reviewed-export"))
            throw new InvalidDataException("Invalid cohort header.");

        DualWindowReplay.Validate(cohort.DualWindowReplay, cohort.EvidenceClass);
        if (cohort.DualWindowReplay is null && cohort.Profiles.Length is < 1 or > 32)
            throw new InvalidDataException("Invalid profile count.");

        if (cohort.DualWindowReplay is not null && cohort.Profiles.Length is > 32)
            throw new InvalidDataException("Invalid profile count.");

        if (cohort.DualWindowReplay is not null)
            ValidateDualWindowFindings(cohort.DualWindowReplay);

        if (cohort.Profiles.Length is < 1 && cohort.DualWindowReplay is null)
            throw new InvalidDataException("The cohort must include profiles or dual-window replay.");

        HashSet<string> profileIds = new(StringComparer.Ordinal);
        foreach (Profile profile in cohort.Profiles)
        {
            if (profile is null || !IsToken(profile.Id) || !profileIds.Add(profile.Id) ||
                profile.Findings.Length is < 1 or > 256 || profile.WeightOverrides.Count > 32)
                throw new InvalidDataException("Invalid or duplicate profile, or profile size exceeded.");

            if (profile.ReviewCutoff is { } cutoff &&
                (cutoff.Capacity < 1 || cutoff.Capacity > profile.Findings.Length || cutoff.CandidateWeightOverrides.Count > 32))
                throw new InvalidDataException("Invalid review cutoff capacity or candidate profile size.");

            var rankedAt = HistoricalCalibration.ParseTimestamp(profile.RankedAt);
            if (profile.ReviewCutoff?.VerifiedReachabilitySensitivityBonus is { } bonus &&
                (!rankedAt.HasValue || bonus is <= 0m or > 1m))
                throw new InvalidDataException("The interaction requires a ranking timestamp and a bonus in (0, 1].");
            BelowCutoffSampling.Validate(profile.ReviewCutoff?.BelowCutoffSampling, profile.ReviewCutoff, rankedAt.HasValue);
            HashSet<string> ids = new(StringComparer.Ordinal);
            foreach (Finding finding in profile.Findings)
            {
                if (finding is null || !IsToken(finding.Id) || !ids.Add(finding.Id) ||
                    (finding.LegacyCompensatingControlsPresent && !finding.HasActiveException) ||
                    finding.Reachability is not (null or "unknown" or "verified_reachable") ||
                    (finding.ReachabilityEvidenceRef is { } evidenceRef && !IsToken(evidenceRef)) ||
                    (finding.RankerExposureEvidenceRef is { } rankerRef && !IsToken(rankerRef)) ||
                    (finding.ReachabilityDecisive == true && finding.ReviewPriority != true) ||
                    !IsBounded(finding.Severity) || !IsBounded(finding.Exposure) || !IsBounded(finding.Exploitability) ||
                    !IsBounded(finding.BusinessCriticality) || !IsBounded(finding.BlastRadius) || !IsBounded(finding.Automation))
                    throw new InvalidDataException("Invalid or duplicate finding within a profile.");

                HistoricalCalibration.ValidateTiming(finding, profile.RankedAt is not null);
                HashSet<string> keys = new(StringComparer.OrdinalIgnoreCase);
                foreach (Metadata entry in finding.Metadata ?? [])
                {
                    if (entry is null || !MetadataKeys.Contains(entry.Key) || !keys.Add(entry.Key) || !IsBounded(entry.Value))
                        throw new InvalidDataException("Invalid or duplicate scoring metadata.");
                }
            }
        }
    }

    public static object Compare(string cohortId, Profile profile)
    {
        var weights = ResolveWeights(profile.WeightOverrides, out var blockers);
        if (blockers.Count > 0)
            return new { profile.Id, status = "unsupported_weight_profile", findingCount = profile.Findings.Length, blockers };

        var historical = HistoricalCalibration.Assemble(profile);
        if (historical is { Findings: null })
            return new { profile.Id, status = "historical_snapshot_unavailable", findingCount = profile.Findings.Length,
                historicalEvidence = historical.Report };

        var cutoff = profile.ReviewCutoff;
        SortedSet<string>? candidateBlockers = null;
        var candidateWeights = cutoff is null ? weights : ResolveWeights(cutoff.CandidateWeightOverrides, out candidateBlockers);
        var rows = (historical?.Findings ?? profile.Findings).OrderBy(finding => finding.Id, StringComparer.Ordinal)
            .Select(finding => Score(finding, weights, candidateBlockers?.Count == 0 ? candidateWeights : null)).ToArray();
        var legacy = Tiers(rows, row => row.Legacy);
        var urgency = Tiers(rows, row => row.Advisory.Urgency.Score);
        var risk = Tiers(rows, row => row.Advisory.ExecutionRisk.Score);
        var comparable = rows.Where(row => row.Advisory.Urgency.Score.HasValue).ToArray();
        var comparableLegacy = Tiers(comparable, row => row.Legacy);

        int reversals = 0, legacyTiesResolved = 0, urgencyTiesIntroduced = 0;
        for (int first = 0; first < comparable.Length; first++)
        {
            for (int second = first + 1; second < comparable.Length; second++)
            {
                var left = comparable[first];
                var right = comparable[second];
                int legacyOrder = Math.Sign(left.Legacy.CompareTo(right.Legacy));
                int urgencyOrder = Math.Sign(urgency.Ranks[right.Id].CompareTo(urgency.Ranks[left.Id]));
                if (legacyOrder * urgencyOrder < 0)
                    reversals++;
                else if (legacyOrder == 0 && urgencyOrder != 0)
                    legacyTiesResolved++;
                else if (legacyOrder != 0 && urgencyOrder == 0)
                    urgencyTiesIntroduced++;
            }
        }

        return new
        {
            profile.Id, status = "compared", findingCount = rows.Length,
            effectiveWeights = weights.OrderBy(item => item.Key).ToDictionary(item => item.Key.ToString(), item => item.Value),
            legacyTiers = legacy.Groups, comparableLegacyTiers = comparableLegacy.Groups,
            urgencyTiers = urgency.Groups, executionRiskTiers = risk.Groups,
            comparison = new { comparableFindings = comparable.Length, strictReversals = reversals, legacyTiesResolved, urgencyTiesIntroduced },
            historicalEvidence = historical?.Report,
            reviewCutoff = cutoff is null ? null : DescribeCutoff(cohortId, rows, legacy, cutoff.Capacity, candidateWeights, candidateBlockers!, profile, historical?.Report),
            findings = rows.Select(row =>
            {
                int? before = Rank(comparableLegacy, row.Id);
                int? after = Rank(urgency, row.Id);
                return new
                {
                    row.Id, legacyScore = row.Legacy, legacyRank = legacy.Ranks[row.Id],
                    comparableLegacyRank = before, urgencyRank = after, urgencyRankChange = before - after,
                    executionRiskRank = Rank(risk, row.Id),
                    urgency = Describe(row.Advisory.Urgency), executionRisk = Describe(row.Advisory.ExecutionRisk),
                };
            }).ToArray(),
        };
    }

    internal static Dictionary<RemediationRiskFactor, decimal> ResolveWeights(
        Dictionary<string, decimal> overrides, out SortedSet<string> blockers)
    {
        var weights = RemediationRiskScoreEvaluator.DefaultWeights().ToDictionary();
        HashSet<RemediationRiskFactor> seen = [];
        blockers = new(StringComparer.Ordinal);
        foreach (var (key, weight) in overrides)
        {
            if (!Factors.TryGetValue(key, out var factor))
                blockers.Add("unknown_weight_factor");
            else if (!seen.Add(factor))
                blockers.Add("duplicate_weight_factor");
            else if (weight is < 0m or > 1m)
                blockers.Add("weight_out_of_range");
            else
                weights[factor] = weight;
        }
        return weights;
    }

    private static object DescribeCutoff(string cohortId, Scored[] rows, Ranking legacy, int capacity,
        Dictionary<RemediationRiskFactor, decimal> candidateWeights, SortedSet<string> blockers,
        Profile profile, HistoricalCalibration.EvidenceReport? historical)
    {
        if (blockers.Count > 0)
            return new { status = "unsupported_candidate_weight_profile", capacity, blockers };

        var bonus = profile.ReviewCutoff?.VerifiedReachabilitySensitivityBonus;
        var baselineWeights = rows[0].Advisory.EffectiveWeights;
        if (bonus.HasValue && !baselineWeights.All(weight => candidateWeights[weight.Key] == weight.Value))
            return new { status = "interaction_requires_matched_weights", capacity };

        // Calibrate a single interaction against the same v1 score. Never modify the baseline or evidence labels.
        var adjustments = bonus is { } points
            ? rows.Where(row => row.Finding.Reachability == "verified_reachable" &&
                row.Advisory.Urgency.Factors.Any(factor => factor.Factor == RemediationRiskFactor.DataSensitivity &&
                    factor.Evidence == RemediationAdvisoryEvidence.Recorded && factor.NormalizedValue >= 0.85m))
                .Select(row =>
                {
                    decimal before = row.Candidate!.Value;
                    decimal after = Math.Min(1m, before + points);
                    return new InteractionAdjustment(row.Id, before, after, after - before);
                }).ToDictionary(row => row.Id, StringComparer.Ordinal)
            : null;
        var interactionExperiment = adjustments is null ? null : new
        {
            configuredBonus = bonus,
            adjustments = adjustments.Values.OrderBy(row => row.Id, StringComparer.Ordinal).ToArray(),
        };
        var baseline = CutoffSelection.Select(legacy.Groups, capacity);
        var candidateRanking = Tiers(rows, row =>
            adjustments is not null && adjustments.TryGetValue(row.Id, out var adjustment)
                ? adjustment.ScoreAfter : row.Candidate);
        var candidate = CutoffSelection.Select(candidateRanking.Groups, capacity);
        var samplingRequest = profile.ReviewCutoff?.BelowCutoffSampling;
        object? belowCutoffSampling = null;
        if (baseline.BoundaryTie.Length > 0 || candidate.BoundaryTie.Length > 0)
        {
            belowCutoffSampling = samplingRequest is null
                ? null
                : BelowCutoffSampling.WithheldBecauseBaselineCutoffAmbiguous();
            return new { status = "ambiguous_cutoff_tie", capacity,
                baselineBoundaryTie = baseline.BoundaryTie, candidateBoundaryTie = candidate.BoundaryTie, interactionExperiment, belowCutoffSampling };
        }

        var findings = rows.ToDictionary(row => row.Id, StringComparer.Ordinal);
        object DescribeMovement(string id)
        {
            var finding = findings[id].Finding;
            return new { id, reachability = finding is { Reachability: "verified_reachable", ReachabilityEvidenceRef: not null }
                ? "verified_reachable" : "unknown" };
        }

        int? CountReviewPriorities(string[] ids) => ids.All(id => findings[id].Finding.ReviewPriority.HasValue)
            ? ids.Count(id => findings[id].Finding.ReviewPriority == true) : null;

        int? baselineReviewPriorities = CountReviewPriorities(baseline.Included);
        int? candidateReviewPriorities = CountReviewPriorities(candidate.Included);
        object? topKCoverageGap = baselineReviewPriorities is null || candidateReviewPriorities is null
            ? new
            {
                baselineTopKUnlabeled = baseline.Included.Count(id => !findings[id].Finding.ReviewPriority.HasValue),
                candidateTopKUnlabeled = candidate.Included.Count(id => !findings[id].Finding.ReviewPriority.HasValue),
            }
            : null;

        var findingsById = rows.ToDictionary(row => row.Id, row => row.Finding, StringComparer.Ordinal);
        BelowCutoffSampling.Result? samplingResult = null;
        if (samplingRequest is not null)
            samplingResult = BelowCutoffSampling.Describe(cohortId, samplingRequest, legacy.Groups, baseline.Included, findingsById);

        belowCutoffSampling = samplingResult?.Report;

        object? missDiagnostics = historical is null ? null : HistoricalCalibration.DescribeRankingMisses(profile, historical,
            rows.Select(row => (row.Finding, RecordedPositiveExposure: row.Advisory.Urgency.Factors.Any(factor =>
                factor.Factor == RemediationRiskFactor.InternetExposure &&
                factor.Evidence == RemediationAdvisoryEvidence.Recorded && factor.NormalizedValue > 0m))),
            baseline.Included, candidate.Included);

        object? sampledMissDiagnostics = null;
        if (historical is not null && samplingResult is not null && samplingResult.SelectedByBand.Count > 0)
        {
            string[] allSampled = samplingResult.SelectedByBand.Values.SelectMany(ids => ids).Distinct(StringComparer.Ordinal).ToArray();
            var projected = rows.Where(row => allSampled.Contains(row.Id, StringComparer.Ordinal))
                .Select(row => (row.Finding, RecordedPositiveExposure: row.Advisory.Urgency.Factors.Any(factor =>
                    factor.Factor == RemediationRiskFactor.InternetExposure &&
                    factor.Evidence == RemediationAdvisoryEvidence.Recorded && factor.NormalizedValue > 0m))).ToArray();
            sampledMissDiagnostics = new
            {
                bandOutcomes = BelowCutoffSampling.BandOutcomes(samplingResult.SelectedByBand, findingsById),
                missDiagnostics = HistoricalCalibration.DescribeRankingMisses(profile, historical, projected, [], []),
                note = "sample_counts_not_extrapolated_to_queue",
            };
        }

        return new
        {
            status = "compared", capacity, interactionExperiment,
            candidateEffectiveWeights = candidateWeights.OrderBy(item => item.Key).ToDictionary(item => item.Key.ToString(), item => item.Value),
            displaced = baseline.Included.Except(candidate.Included, StringComparer.Ordinal).Select(DescribeMovement).ToArray(),
            entered = candidate.Included.Except(baseline.Included, StringComparer.Ordinal).Select(DescribeMovement).ToArray(),
            baselineReviewPriorities,
            candidateReviewPriorities,
            topKCoverageGap,
            missDiagnostics,
            belowCutoffSampling,
            sampledMissDiagnostics = topKCoverageGap is null ? sampledMissDiagnostics : new
            {
                status = "withheld_incomplete_top_k_labels",
                topKCoverageGap,
            },
        };
    }

    private static void ValidateDualWindowFindings(DualWindowReplay.Config config)
    {
        foreach (DualWindowReplay.ReplayWindow window in config.Windows)
        {
            if (config.Capacity > window.Findings.Length)
                throw new InvalidDataException("Dual-window replay capacity exceeds a window queue size.");

            HashSet<string> ids = new(StringComparer.Ordinal);
            foreach (Finding finding in window.Findings)
            {
                if (finding is null || !IsToken(finding.Id) || !ids.Add(finding.Id) ||
                    (finding.LegacyCompensatingControlsPresent && !finding.HasActiveException) ||
                    finding.Reachability is not (null or "unknown" or "verified_reachable") ||
                    (finding.ReachabilityEvidenceRef is { } evidenceRef && !IsToken(evidenceRef)) ||
                    (finding.RankerExposureEvidenceRef is { } rankerRef && !IsToken(rankerRef)) ||
                    (finding.ReachabilityDecisive == true && finding.ReviewPriority != true) ||
                    !IsBounded(finding.Severity) || !IsBounded(finding.Exposure) || !IsBounded(finding.Exploitability) ||
                    !IsBounded(finding.BusinessCriticality) || !IsBounded(finding.BlastRadius) || !IsBounded(finding.Automation))
                    throw new InvalidDataException("Invalid or duplicate finding within a dual-window replay.");

                HistoricalCalibration.ValidateTiming(finding, historical: true);
                HashSet<string> keys = new(StringComparer.OrdinalIgnoreCase);
                foreach (Metadata entry in finding.Metadata ?? [])
                {
                    if (entry is null || !MetadataKeys.Contains(entry.Key) || !keys.Add(entry.Key) || !IsBounded(entry.Value))
                        throw new InvalidDataException("Invalid or duplicate scoring metadata.");
                }
            }
        }
    }

    private static Scored Score(Finding finding, Dictionary<RemediationRiskFactor, decimal> weights,
        Dictionary<RemediationRiskFactor, decimal>? candidateWeights)
    {
        var record = new OperationalSecurityFindingRecord
        {
            Severity = finding.Severity, Exposure = finding.Exposure, Exploitability = finding.Exploitability,
            BusinessCriticality = finding.BusinessCriticality, BlastRadius = finding.BlastRadius,
        };
        var metadata = (finding.Metadata ?? []).Select(item => new OperationalSecurityFindingMetadataRecord
        {
            MetadataKey = item.Key, MetadataValue = item.Value,
        }).ToArray();
        RemediationAutomationLevel? automation = string.IsNullOrWhiteSpace(finding.Automation) ? null
            : Automation.TryGetValue(finding.Automation.Trim(), out var value) ? value : (RemediationAutomationLevel)(-1);
        decimal LegacyScore(Dictionary<RemediationRiskFactor, decimal> profileWeights) =>
            RemediationRiskScoreEvaluator.Evaluate(record, metadata, finding.HasActiveException,
                finding.LegacyCompensatingControlsPresent ? "present" : null, automation, finding.RollbackDefined == true, profileWeights).TotalScore;
        var advisory = RemediationRiskScoreEvaluator.EvaluateAdvisory(record, metadata,
            finding.VerifiedCompensatingControls, automation, finding.RollbackDefined, weights);
        return new(finding, LegacyScore(weights), advisory, candidateWeights is null ? null : LegacyScore(candidateWeights));
    }

    private static object Describe(RemediationAdvisoryAxis axis) => new
    {
        axis.Score, axis.LowerBound, axis.UpperBound,
        status = axis.Score.HasValue ? "scored" : axis.LowerBound.HasValue ? "unresolved_evidence" : "unweighted_axis",
        unresolved = axis.Factors.Where(factor => factor.Evidence != RemediationAdvisoryEvidence.Recorded)
            .Select(factor => new { factor = factor.Factor.ToString(), evidence = factor.Evidence.ToString(), weighted = factor.Weight > 0m }).ToArray(),
    };

    private static Ranking Tiers(IEnumerable<Scored> rows, Func<Scored, decimal?> score)
    {
        string[][] groups = rows.Select(row => (row.Id, Score: score(row))).Where(row => row.Score.HasValue)
            .GroupBy(row => row.Score).OrderByDescending(group => group.Key)
            .Select(group => group.Select(row => row.Id).Order(StringComparer.Ordinal).ToArray()).ToArray();
        Dictionary<string, int> ranks = new(StringComparer.Ordinal);
        int rank = 1;
        foreach (string[] group in groups)
        {
            foreach (string id in group)
                ranks.Add(id, rank);
            rank += group.Length;
        }
        return new(groups, ranks);
    }

    private static int? Rank(Ranking ranking, string id) => ranking.Ranks.TryGetValue(id, out int result) ? result : null;

    private static bool IsBounded(string? value) => value is null || (value.Length <= 128 && !value.Any(char.IsControl));
    internal static bool IsToken(string value) => value.Length is > 0 and <= 64
        && value[0] is >= 'a' and <= 'z' && value.All(c => c is >= 'a' and <= 'z' or >= '0' and <= '9' or '.' or '_' or '-');

    private sealed record InteractionAdjustment(string Id, decimal ScoreBefore, decimal ScoreAfter, decimal AppliedBonus);

    private sealed record Scored(Finding Finding, decimal Legacy, RemediationRiskAdvisoryReport Advisory, decimal? Candidate)
    {
        public string Id => Finding.Id;
    }
    private sealed record Ranking(string[][] Groups, Dictionary<string, int> Ranks);
}

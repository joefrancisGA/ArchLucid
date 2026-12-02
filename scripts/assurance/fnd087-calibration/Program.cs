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
        .Select(Calibration.Compare).ToArray();
    Console.WriteLine(JsonSerializer.Serialize(new
    {
        schemaVersion = 1, cohort.CohortId, cohort.EvidenceClass, cohortSha256 = digest,
        legacyRule = RemediationPrioritizationConstants.RuleVersion,
        advisoryRule = RemediationRiskScoreEvaluator.AdvisoryRuleVersion,
        activationAuthorized = false, profiles,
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

internal sealed record Cohort(int SchemaVersion, string CohortId, string EvidenceClass, Profile[] Profiles);
internal sealed record Profile(string Id, Dictionary<string, decimal> WeightOverrides, Finding[] Findings);
internal sealed record Finding(string Id, bool HasActiveException, bool LegacyCompensatingControlsPresent,
    string? Severity = null, string? Exposure = null, string? Exploitability = null, string? BusinessCriticality = null,
    string? BlastRadius = null, string? Automation = null, bool? RollbackDefined = null,
    bool? VerifiedCompensatingControls = null, Metadata[]? Metadata = null);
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
            cohort.EvidenceClass is not ("synthetic" or "reviewed-export") || cohort.Profiles.Length is < 1 or > 32)
            throw new InvalidDataException("Invalid cohort header or profile count.");

        HashSet<string> profileIds = new(StringComparer.Ordinal);
        foreach (Profile profile in cohort.Profiles)
        {
            if (profile is null || !IsToken(profile.Id) || !profileIds.Add(profile.Id) ||
                profile.Findings.Length is < 1 or > 256 || profile.WeightOverrides.Count > 32)
                throw new InvalidDataException("Invalid or duplicate profile, or profile size exceeded.");

            HashSet<string> ids = new(StringComparer.Ordinal);
            foreach (Finding finding in profile.Findings)
            {
                if (finding is null || !IsToken(finding.Id) || !ids.Add(finding.Id) ||
                    (finding.LegacyCompensatingControlsPresent && !finding.HasActiveException) ||
                    !IsBounded(finding.Severity) || !IsBounded(finding.Exposure) || !IsBounded(finding.Exploitability) ||
                    !IsBounded(finding.BusinessCriticality) || !IsBounded(finding.BlastRadius) || !IsBounded(finding.Automation))
                    throw new InvalidDataException("Invalid or duplicate finding within a profile.");

                HashSet<string> keys = new(StringComparer.OrdinalIgnoreCase);
                foreach (Metadata entry in finding.Metadata ?? [])
                {
                    if (entry is null || !MetadataKeys.Contains(entry.Key) || !keys.Add(entry.Key) || !IsBounded(entry.Value))
                        throw new InvalidDataException("Invalid or duplicate scoring metadata.");
                }
            }
        }
    }

    public static object Compare(Profile profile)
    {
        var weights = RemediationRiskScoreEvaluator.DefaultWeights().ToDictionary();
        HashSet<RemediationRiskFactor> seen = [];
        SortedSet<string> blockers = new(StringComparer.Ordinal);
        foreach (var (key, weight) in profile.WeightOverrides)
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
        if (blockers.Count > 0)
            return new { profile.Id, status = "unsupported_weight_profile", findingCount = profile.Findings.Length, blockers };

        var rows = profile.Findings.OrderBy(finding => finding.Id, StringComparer.Ordinal)
            .Select(finding => Score(finding, weights)).ToArray();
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

    private static Scored Score(Finding finding, Dictionary<RemediationRiskFactor, decimal> weights)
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
        var legacy = RemediationRiskScoreEvaluator.Evaluate(record, metadata, finding.HasActiveException,
            finding.LegacyCompensatingControlsPresent ? "present" : null, automation, finding.RollbackDefined == true, weights);
        var advisory = RemediationRiskScoreEvaluator.EvaluateAdvisory(record, metadata,
            finding.VerifiedCompensatingControls, automation, finding.RollbackDefined, weights);
        return new(finding.Id, legacy.TotalScore, advisory);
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
    private static bool IsToken(string value) => value.Length is > 0 and <= 64
        && value[0] is >= 'a' and <= 'z' && value.All(c => c is >= 'a' and <= 'z' or >= '0' and <= '9' or '.' or '_' or '-');

    private sealed record Scored(string Id, decimal Legacy, RemediationRiskAdvisoryReport Advisory);
    private sealed record Ranking(string[][] Groups, Dictionary<string, int> Ranks);
}

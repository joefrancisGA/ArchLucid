using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

using ArchLucid.Application.InfraEvidence.RemediationPrioritization;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Persistence.InfraEvidence;

using Moq;

using Xunit.Abstractions;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class RemediationRiskRankingCohortTests(ITestOutputHelper output)
{
    private const string FixtureSha256 = "c00c7e4a6012709d86e88063ae43aaf62ec09f93cc7d4b63d74e943ef422a21e";

    [Fact]
    public async Task Pinned_cohort_matches_worked_scores_order_and_ties()
    {
        Cohort cohort = LoadCohort();
        var runs = await CompareAsync(cohort, cohort.Profiles, cohort.Findings);
        output.WriteLine($"{cohort.CohortVersion} sha256:{FixtureSha256}");

        foreach (Profile profile in cohort.Profiles)
        {
            var rows = runs[profile.Id];
            Assert.Equal(profile.Expected.Keys.Order(StringComparer.Ordinal), rows.Keys.Order(StringComparer.Ordinal));

            foreach (var (id, expected) in profile.Expected)
            {
                Observed measured = rows[id];
                Assert.Equal(expected.Legacy, measured.Legacy);
                Assert.Equal(WorkedAxis(expected.UrgencyPoints, expected.UrgencyPointsRange, profile.UrgencyWeightTotal),
                    measured.Urgency);
                Assert.Equal(WorkedAxis(expected.ExecutionRisk, expected.ExecutionRiskRange, 1m), measured.ExecutionRisk);
            }

            // These are test-only score tiers, not a proposed runtime sort or tie breaker.
            // Rejecting unavailable point estimates prevents null from being ranked as zero.
            CheckTiers(profile.Id, "legacy", profile.LegacyOrder, rows, row => row.Legacy);
            CheckTiers(profile.Id, "urgency", profile.UrgencyOrder, rows, row => row.Urgency.Score);
            CheckTiers(profile.Id, "execution", profile.ExecutionOrder, rows, row => row.ExecutionRisk.Score);
        }
    }

    [Fact]
    public async Task Tenant_and_finding_input_order_do_not_change_score_or_evidence_bounds()
    {
        Cohort cohort = LoadCohort();
        var forward = await CompareAsync(cohort, cohort.Profiles, cohort.Findings);
        var reverse = await CompareAsync(cohort, cohort.Profiles.Reverse(), cohort.Findings.Reverse().ToArray());

        foreach (Profile profile in cohort.Profiles)
        {
            var rows = forward[profile.Id];

            foreach (Finding finding in cohort.Findings)
                Assert.Equal(rows[finding.Id], reverse[profile.Id][finding.Id]);
        }

        // The two tenant overrides exercise different advisory axes on the same inputs.

        foreach (Finding finding in cohort.Findings)
        {
            Observed baseline = forward["default"][finding.Id];
            Assert.Equal(baseline.ExecutionRisk, forward["severity-emphasis"][finding.Id].ExecutionRisk);
            Assert.Equal(baseline.Urgency, forward["rollback-emphasis"][finding.Id].Urgency);
        }
    }

    private void CheckTiers(string profile, string axis, string[][] expected,
        IReadOnlyDictionary<string, Observed> rows, Func<Observed, decimal?> select)
    {
        string[] tiers = rows
            .Select(row => (Id: row.Key, Score: select(row.Value)))
            .Where(row => row.Score.HasValue)
            .GroupBy(row => row.Score)
            .OrderByDescending(group => group.Key)
            .Select(group => string.Join(" = ", group.Select(row => row.Id).Order(StringComparer.Ordinal)))
            .ToArray();
        Assert.Equal(expected.Select(tier => string.Join(" = ", tier)), tiers);
        var unavailable = rows.Where(row => !select(row.Value).HasValue).Select(row => row.Key).Order(StringComparer.Ordinal);
        output.WriteLine($"{profile} {axis}: {string.Join(" > ", tiers)}; unavailable: {string.Join(", ", unavailable)}");
    }

    private static async Task<Dictionary<string, Dictionary<string, Observed>>> CompareAsync(
        Cohort cohort, IEnumerable<Profile> profiles, IReadOnlyList<Finding> findings)
    {
        Mock<IRemediationPrioritizationRepository> repository = new(MockBehavior.Strict);

        foreach (Profile profile in cohort.Profiles)
        {
            RemediationPrioritizationWeightsRecord? record = profile.WeightOverrides is null
                ? null
                : new() { WeightsJson = JsonSerializer.Serialize(profile.WeightOverrides) };
            repository.Setup(store => store.TryGetWeightsAsync(profile.TenantId, CancellationToken.None)).ReturnsAsync(record);
        }

        var reader = new RemediationPrioritizationService(
            new Mock<IProjectScopedOperationalSecurityFindingRepository>(MockBehavior.Strict).Object,
            new Mock<ISecurityEvidencePathRepository>(MockBehavior.Strict).Object,
            ArchLucid.TestSupport.InfraEvidence.SecurityEvidencePathSearchCoverageTestDoubles.Empty(),
            new Mock<IOperationalSecurityExceptionRepository>(MockBehavior.Strict).Object,
            new Mock<IRemediationPatternMatchRepository>(MockBehavior.Strict).Object,
            new Mock<IRemediationPatternRepository>(MockBehavior.Strict).Object,
            repository.Object);
        Dictionary<string, Dictionary<string, Observed>> result = new(StringComparer.Ordinal);

        foreach (Profile profile in profiles)
        {
            var weights = await reader.GetWeightsAsync(new ScopeContext { TenantId = profile.TenantId });
            result.Add(profile.Id, findings.ToDictionary(finding => finding.Id,
                finding => CompareFinding(cohort.SharedEvidence, finding, weights), StringComparer.Ordinal));
        }
        repository.VerifyAll();
        repository.VerifyNoOtherCalls();
        return result;
    }

    private static Observed CompareFinding(Evidence shared, Finding input,
        IReadOnlyDictionary<RemediationRiskFactor, decimal> weights)
    {
        OperationalSecurityFindingRecord finding = new()
        {
            Severity = input.Severity,
            Exposure = input.Exposure,
            Exploitability = shared.Exploitability,
            BusinessCriticality = shared.BusinessCriticality,
            BlastRadius = shared.BlastRadius,
        };
        OperationalSecurityFindingMetadataRecord[] metadata =
        [
            new() { MetadataKey = "knownExploitation", MetadataValue = shared.KnownExploitation },
            new() { MetadataKey = "identityControlPlaneImpact", MetadataValue = shared.IdentityImpact },
            new() { MetadataKey = "dataSensitivity", MetadataValue = shared.DataSensitivity },
        ];
        var legacy = RemediationRiskScoreEvaluator.Evaluate(finding, metadata, hasActiveException: false,
            compensatingControls: null, shared.Automation, input.RollbackDefined == true, weights);
        var advisory = RemediationRiskScoreEvaluator.EvaluateAdvisory(finding, metadata,
            shared.VerifiedCompensatingControls, shared.Automation, input.RollbackDefined, weights);
        Assert.Equal("IE15-priority-v1", RemediationPrioritizationConstants.RuleVersion);
        Assert.Equal("IE15-priority-v2-shadow", advisory.RuleVersion);
        return new(legacy.TotalScore, ReadAxis(advisory.Urgency), ReadAxis(advisory.ExecutionRisk));
    }

    private static Axis ReadAxis(RemediationAdvisoryAxis axis) => new(axis.Score, axis.LowerBound, axis.UpperBound);

    private static Axis WorkedAxis(decimal? point, decimal[]? range, decimal denominator)
    {
        if (point is { } recorded)
        {
            Assert.Null(range);
            decimal value = recorded / denominator;
            return new(value, value, value);
        }

        Assert.NotNull(range);
        Assert.Equal(2, range.Length);
        return new(null, range[0] / denominator, range[1] / denominator);
    }

    private static Cohort LoadCohort()
    {
        using Stream? stream = typeof(RemediationRiskRankingCohortTests).Assembly
            .GetManifestResourceStream("FND087.RemediationRiskRanking.v1.json");
        Assert.NotNull(stream);
        using StreamReader reader = new(stream);
        string json = reader.ReadToEnd().Replace("\r\n", "\n", StringComparison.Ordinal);
        Assert.Equal(FixtureSha256, Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(json))));
        var options = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
        options.Converters.Add(new JsonStringEnumConverter<RemediationAutomationLevel>(allowIntegerValues: false));
        return JsonSerializer.Deserialize<Cohort>(json, options)
            ?? throw new InvalidOperationException("FND-087 cohort resource was empty.");
    }

    private sealed record Cohort(string CohortVersion, Evidence SharedEvidence, Finding[] Findings, Profile[] Profiles);
    private sealed record Evidence(string Exploitability, string BusinessCriticality, string BlastRadius,
        string KnownExploitation, string IdentityImpact, string DataSensitivity,
        RemediationAutomationLevel Automation, bool VerifiedCompensatingControls);
    private sealed record Finding(string Id, string Severity, string? Exposure, bool? RollbackDefined);
    private sealed record Profile(string Id, Guid TenantId, Dictionary<string, decimal>? WeightOverrides,
        decimal UrgencyWeightTotal, string[][] LegacyOrder, string[][] UrgencyOrder, string[][] ExecutionOrder,
        Dictionary<string, Expected> Expected);
    private sealed record Expected(decimal Legacy, decimal? UrgencyPoints, decimal[]? UrgencyPointsRange,
        decimal? ExecutionRisk, decimal[]? ExecutionRiskRange);
    private sealed record Observed(decimal Legacy, Axis Urgency, Axis ExecutionRisk);
    private sealed record Axis(decimal? Score, decimal? Lower, decimal? Upper);
}

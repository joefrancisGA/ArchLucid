using System.Globalization;
using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.InfraEvidence;

[Trait("Category", "Unit")]
public sealed class SecurityEvidencePathRankDetailResponseDeserializationTests
{
    private static readonly Guid PathId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    private static readonly Guid SnapshotId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    private static readonly DateTime ComputedUtc = DateTime.Parse(
        "2026-12-10T18:00:00Z",
        CultureInfo.InvariantCulture,
        DateTimeStyles.RoundtripKind);

    private const string PopulatedJson = """
        {
          "pathId": "11111111-1111-1111-1111-111111111111",
          "snapshotId": "22222222-2222-2222-2222-222222222222",
          "rankOrder": 2,
          "ruleVersion": "rank-v3",
          "technicalExposureScore": 1.25,
          "privilegeDepthScore": 2.5,
          "blastRadiusScore": 3.75,
          "businessConsequenceScore": 4.5,
          "confidenceBandScore": 0.5,
          "compositeSortScore": 9.125,
          "explanationSummary": "public ingress reaches a key vault",
          "breakdownJson": "{\"step\":1}",
          "pathKind": "network",
          "pathConfidenceBand": "high",
          "dimensionProse": {
            "technicalExposure": "public ip",
            "privilegeDepth": "owner",
            "blastRadius": "subscription",
            "businessConsequence": "customer data",
            "confidenceBand": "high",
            "overall": "review first"
          },
          "computedUtc": "2026-12-10T18:00:00Z",
          "nextStoredPathRankContext": "next path is rank 3"
        }
        """;

    [Fact]
    public void Deserialize_null_dimension_prose_yields_non_null_prose_not_null()
    {
        const string json = """
            {
              "dimensionProse": null
            }
            """;

        SecurityEvidencePathRankDetailResponse? response =
            JsonSerializer.Deserialize<SecurityEvidencePathRankDetailResponse>(json, ContractJson.Default);

        response.Should().NotBeNull();
        // The init setter replaces a JSON null with a new prose object.
        response!.DimensionProse.Should().NotBeNull();
        response.DimensionProse.TechnicalExposure.Should().BeEmpty();
        response.DimensionProse.Overall.Should().BeEmpty();
    }

    [Fact]
    public void Deserialize_omitted_payload_keeps_empty_rank_defaults()
    {
        const string json = "{}";

        SecurityEvidencePathRankDetailResponse? response =
            JsonSerializer.Deserialize<SecurityEvidencePathRankDetailResponse>(json, ContractJson.Default);

        response.Should().NotBeNull();
        // Omitted properties never call init setters, so field initializers remain.
        response!.PathId.Should().Be(Guid.Empty);
        response.SnapshotId.Should().Be(Guid.Empty);
        response.RankOrder.Should().Be(0);
        response.RuleVersion.Should().BeEmpty();
        response.TechnicalExposureScore.Should().Be(0m);
        response.PrivilegeDepthScore.Should().Be(0m);
        response.BlastRadiusScore.Should().Be(0m);
        response.BusinessConsequenceScore.Should().BeNull();
        response.ConfidenceBandScore.Should().Be(0m);
        response.CompositeSortScore.Should().Be(0m);
        response.ExplanationSummary.Should().BeEmpty();
        response.BreakdownJson.Should().BeEmpty();
        response.PathKind.Should().BeEmpty();
        response.PathConfidenceBand.Should().BeEmpty();
        response.DimensionProse.Should().NotBeNull();
        response.DimensionProse.TechnicalExposure.Should().BeEmpty();
        response.ComputedUtc.Should().Be(default(DateTime));
        response.NextStoredPathRankContext.Should().BeEmpty();
        response.StateAwarePathAuthority.Should().BeNull();
    }

    [Fact]
    public void Deserialize_preserves_rank_scores_and_prose()
    {
        SecurityEvidencePathRankDetailResponse? response =
            JsonSerializer.Deserialize<SecurityEvidencePathRankDetailResponse>(PopulatedJson, ContractJson.Default);

        response.Should().NotBeNull();
        AssertPopulatedRank(response!);
    }

    [Fact]
    public void Deserialize_round_trips_rank_detail()
    {
        SecurityEvidencePathRankDetailResponse? response =
            JsonSerializer.Deserialize<SecurityEvidencePathRankDetailResponse>(PopulatedJson, ContractJson.Default);

        response.Should().NotBeNull();
        string roundTrip = JsonSerializer.Serialize(response, ContractJson.Default);
        SecurityEvidencePathRankDetailResponse? restored =
            JsonSerializer.Deserialize<SecurityEvidencePathRankDetailResponse>(roundTrip, ContractJson.Default);

        restored.Should().NotBeNull();
        AssertPopulatedRank(restored!);
        restored.DimensionProse.TechnicalExposure.Should().Be(response!.DimensionProse.TechnicalExposure);
        restored.DimensionProse.Overall.Should().Be(response.DimensionProse.Overall);
    }

    private static void AssertPopulatedRank(SecurityEvidencePathRankDetailResponse response)
    {
        response.PathId.Should().Be(PathId);
        response.SnapshotId.Should().Be(SnapshotId);
        response.RankOrder.Should().Be(2);
        response.RuleVersion.Should().Be("rank-v3");
        response.TechnicalExposureScore.Should().Be(1.25m);
        response.PrivilegeDepthScore.Should().Be(2.5m);
        response.BlastRadiusScore.Should().Be(3.75m);
        response.BusinessConsequenceScore.Should().Be(4.5m);
        response.ConfidenceBandScore.Should().Be(0.5m);
        response.CompositeSortScore.Should().Be(9.125m);
        response.ExplanationSummary.Should().Be("public ingress reaches a key vault");
        response.BreakdownJson.Should().Be("{\"step\":1}");
        response.PathKind.Should().Be("network");
        response.PathConfidenceBand.Should().Be("high");
        response.DimensionProse.TechnicalExposure.Should().Be("public ip");
        response.DimensionProse.PrivilegeDepth.Should().Be("owner");
        response.DimensionProse.BlastRadius.Should().Be("subscription");
        response.DimensionProse.BusinessConsequence.Should().Be("customer data");
        response.DimensionProse.ConfidenceBand.Should().Be("high");
        response.DimensionProse.Overall.Should().Be("review first");
        response.ComputedUtc.Should().Be(ComputedUtc);
        response.NextStoredPathRankContext.Should().Be("next path is rank 3");
        // Omitted nullable authority stays null; Default also omits it on serialize.
        response.StateAwarePathAuthority.Should().BeNull();
    }
}

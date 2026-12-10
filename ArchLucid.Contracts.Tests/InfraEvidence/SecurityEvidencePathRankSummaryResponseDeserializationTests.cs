using System.Globalization;
using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.InfraEvidence;

[Trait("Category", "Unit")]
public sealed class SecurityEvidencePathRankSummaryResponseDeserializationTests
{
    private static readonly Guid PathId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    private static readonly Guid SnapshotId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    private static readonly Guid CutPointId = Guid.Parse("33333333-3333-3333-3333-333333333333");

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
          "pathKind": "network",
          "pathConfidenceBand": "high",
          "computedUtc": "2026-12-10T18:00:00Z",
          "aiAgentExposure": true,
          "aiRetrievalStoreWriteExposure": false,
          "aiEgressExposure": true,
          "aiDeclaredInfluenceExposure": false,
          "relatedCutPoints": [
            {
              "cutPointId": "33333333-3333-3333-3333-333333333333",
              "cutOrder": 1,
              "cutKind": "nsg",
              "leverageScore": 0.8,
              "collapsedPathIds": null
            }
          ]
        }
        """;

    [Fact]
    public void Deserialize_null_related_cut_points_yields_empty_list_not_null()
    {
        const string json = """
            {
              "relatedCutPoints": null
            }
            """;

        SecurityEvidencePathRankSummaryResponse? response =
            JsonSerializer.Deserialize<SecurityEvidencePathRankSummaryResponse>(json, ContractJson.Default);

        response.Should().NotBeNull();
        response!.RelatedCutPoints.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_null_collapsed_path_ids_yields_empty_list_not_null()
    {
        const string json = """
            {
              "relatedCutPoints": [
                {
                  "collapsedPathIds": null,
                  "evidenceReferences": null
                }
              ]
            }
            """;

        SecurityEvidencePathRankSummaryResponse? response =
            JsonSerializer.Deserialize<SecurityEvidencePathRankSummaryResponse>(json, ContractJson.Default);

        response.Should().NotBeNull();
        SecurityEvidenceCutPointSummaryResponse cutPoint = response!.RelatedCutPoints.Should().ContainSingle().Subject;
        cutPoint.CollapsedPathIds.Should().NotBeNull().And.BeEmpty();
        cutPoint.EvidenceReferences.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_omitted_payload_keeps_empty_summary_defaults()
    {
        const string json = "{}";

        SecurityEvidencePathRankSummaryResponse? response =
            JsonSerializer.Deserialize<SecurityEvidencePathRankSummaryResponse>(json, ContractJson.Default);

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
        response.PathKind.Should().BeEmpty();
        response.PathConfidenceBand.Should().BeEmpty();
        response.ComputedUtc.Should().Be(default(DateTime));
        response.AiAgentExposure.Should().BeFalse();
        response.AiRetrievalStoreWriteExposure.Should().BeFalse();
        response.AiEgressExposure.Should().BeFalse();
        response.AiDeclaredInfluenceExposure.Should().BeFalse();
        response.RelatedCutPoints.Should().NotBeNull().And.BeEmpty();
        response.StateAwarePathAuthority.Should().BeNull();
    }

    [Fact]
    public void Deserialize_preserves_rank_summary_and_cut_point()
    {
        SecurityEvidencePathRankSummaryResponse? response =
            JsonSerializer.Deserialize<SecurityEvidencePathRankSummaryResponse>(PopulatedJson, ContractJson.Default);

        response.Should().NotBeNull();
        AssertPopulatedSummary(response!);
    }

    [Fact]
    public void Deserialize_round_trips_rank_summary()
    {
        SecurityEvidencePathRankSummaryResponse? response =
            JsonSerializer.Deserialize<SecurityEvidencePathRankSummaryResponse>(PopulatedJson, ContractJson.Default);

        response.Should().NotBeNull();
        string roundTrip = JsonSerializer.Serialize(response, ContractJson.Default);
        SecurityEvidencePathRankSummaryResponse? restored =
            JsonSerializer.Deserialize<SecurityEvidencePathRankSummaryResponse>(roundTrip, ContractJson.Default);

        restored.Should().NotBeNull();
        AssertPopulatedSummary(restored!);
    }

    private static void AssertPopulatedSummary(SecurityEvidencePathRankSummaryResponse response)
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
        response.PathKind.Should().Be("network");
        response.PathConfidenceBand.Should().Be("high");
        response.ComputedUtc.Should().Be(ComputedUtc);
        response.AiAgentExposure.Should().BeTrue();
        response.AiRetrievalStoreWriteExposure.Should().BeFalse();
        response.AiEgressExposure.Should().BeTrue();
        response.AiDeclaredInfluenceExposure.Should().BeFalse();
        SecurityEvidenceCutPointSummaryResponse cutPoint = response.RelatedCutPoints.Should().ContainSingle().Subject;
        cutPoint.CutPointId.Should().Be(CutPointId);
        cutPoint.CutOrder.Should().Be(1);
        cutPoint.CutKind.Should().Be("nsg");
        cutPoint.LeverageScore.Should().Be(0.8m);
        // A JSON null list is coalesced to empty, and Default omits it on the way back out.
        cutPoint.CollapsedPathIds.Should().NotBeNull().And.BeEmpty();
        response.StateAwarePathAuthority.Should().BeNull();
    }
}

using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.InfraEvidence;

[Trait("Category", "Unit")]
public sealed class SecurityEvidencePathDetailResponseDeserializationTests
{
    private static readonly Guid PathId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    private static readonly Guid SnapshotId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    private static readonly Guid CitingFindingId = Guid.Parse("33333333-3333-3333-3333-333333333333");

    private const string PopulatedJson = """
        {
          "pathId": "11111111-1111-1111-1111-111111111111",
          "snapshotId": "22222222-2222-2222-2222-222222222222",
          "pathKind": "network",
          "pathConfidenceBand": "high",
          "weakestHopOrdinal": 1,
          "weakestHopReason": "inferred edge",
          "hops": [
            {
              "hopOrdinal": 1,
              "fromNodeLabel": "public ip",
              "toNodeLabel": "key vault",
              "edgeType": "network",
              "provenanceKind": "observed",
              "hopConfidenceBand": "high",
              "evidenceReference": "finding:ingress"
            }
          ],
          "citingFindingIds": ["33333333-3333-3333-3333-333333333333"],
          "weakestHop": {
            "hopOrdinal": 1,
            "edgeType": "network",
            "hopConfidenceBand": "medium",
            "provenanceKind": "inferred",
            "reason": "inferred edge"
          },
          "explanationTemplate": {
            "actor": "internet",
            "asset": "key vault",
            "architectSentence": "internet reaches the key vault"
          },
          "routing": [
            {
              "role": "reader",
              "displayName": "ops",
              "provenanceKind": "observed",
              "sourceReference": "rbac"
            }
          ],
          "hypotheses": null,
          "relatedCutPoints": null
        }
        """;

    [Fact]
    public void Deserialize_null_hops_and_citing_finding_ids_yields_empty_lists_not_null()
    {
        const string json = """
            {
              "hops": null,
              "citingFindingIds": null
            }
            """;

        SecurityEvidencePathDetailResponse? detail =
            JsonSerializer.Deserialize<SecurityEvidencePathDetailResponse>(json, ContractJson.Default);

        detail.Should().NotBeNull();
        detail!.Hops.Should().NotBeNull().And.BeEmpty();
        detail.CitingFindingIds.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_null_routing_yields_empty_list_not_null()
    {
        const string json = """
            {
              "routing": null
            }
            """;

        SecurityEvidencePathDetailResponse? detail =
            JsonSerializer.Deserialize<SecurityEvidencePathDetailResponse>(json, ContractJson.Default);

        detail.Should().NotBeNull();
        detail!.Routing.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_null_hypotheses_and_cut_points_yield_empty_lists()
    {
        const string json = """
            {
              "hypotheses": null,
              "relatedCutPoints": null
            }
            """;

        SecurityEvidencePathDetailResponse? detail =
            JsonSerializer.Deserialize<SecurityEvidencePathDetailResponse>(json, ContractJson.Default);

        detail.Should().NotBeNull();
        detail!.Hypotheses.Should().NotBeNull().And.BeEmpty();
        detail.RelatedCutPoints.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_null_explanation_template_yields_non_null_template_not_null()
    {
        const string json = """
            {
              "explanationTemplate": null
            }
            """;

        SecurityEvidencePathDetailResponse? detail =
            JsonSerializer.Deserialize<SecurityEvidencePathDetailResponse>(json, ContractJson.Default);

        detail.Should().NotBeNull();
        // The init setter replaces a JSON null with a new template object.
        detail!.ExplanationTemplate.Should().NotBeNull();
        detail.ExplanationTemplate.Actor.Should().BeNull();
        detail.ExplanationTemplate.ArchitectSentence.Should().BeNull();
    }

    [Fact]
    public void Deserialize_null_weakest_hop_remains_null()
    {
        const string json = """
            {
              "weakestHop": null
            }
            """;

        SecurityEvidencePathDetailResponse? detail =
            JsonSerializer.Deserialize<SecurityEvidencePathDetailResponse>(json, ContractJson.Default);

        detail.Should().NotBeNull();
        detail!.WeakestHop.Should().BeNull();
    }

    [Fact]
    public void Deserialize_omitted_payload_keeps_empty_path_defaults()
    {
        const string json = "{}";

        SecurityEvidencePathDetailResponse? detail =
            JsonSerializer.Deserialize<SecurityEvidencePathDetailResponse>(json, ContractJson.Default);

        detail.Should().NotBeNull();
        // Omitted properties never call init setters, so field initializers remain.
        detail!.PathId.Should().Be(Guid.Empty);
        detail.SnapshotId.Should().Be(Guid.Empty);
        detail.PathKind.Should().BeEmpty();
        detail.PathConfidenceBand.Should().BeEmpty();
        detail.WeakestHopOrdinal.Should().Be(0);
        detail.WeakestHopReason.Should().BeEmpty();
        detail.CrownJewelAssertionId.Should().BeNull();
        detail.Hops.Should().NotBeNull().And.BeEmpty();
        detail.CitingFindingIds.Should().NotBeNull().And.BeEmpty();
        detail.WeakestHop.Should().BeNull();
        detail.ExplanationTemplate.Should().NotBeNull();
        detail.ExplanationTemplate.Actor.Should().BeNull();
        detail.StateAwarePathAuthority.Should().BeNull();
        detail.RelatedCutPoints.Should().NotBeNull().And.BeEmpty();
        detail.Routing.Should().NotBeNull().And.BeEmpty();
        detail.Hypotheses.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_preserves_path_hops_and_template()
    {
        SecurityEvidencePathDetailResponse? detail =
            JsonSerializer.Deserialize<SecurityEvidencePathDetailResponse>(PopulatedJson, ContractJson.Default);

        detail.Should().NotBeNull();
        AssertPopulatedDetail(detail!);
    }

    [Fact]
    public void Deserialize_round_trips_path_detail()
    {
        SecurityEvidencePathDetailResponse? detail =
            JsonSerializer.Deserialize<SecurityEvidencePathDetailResponse>(PopulatedJson, ContractJson.Default);

        detail.Should().NotBeNull();
        string roundTrip = JsonSerializer.Serialize(detail, ContractJson.Default);
        SecurityEvidencePathDetailResponse? restored =
            JsonSerializer.Deserialize<SecurityEvidencePathDetailResponse>(roundTrip, ContractJson.Default);

        restored.Should().NotBeNull();
        AssertPopulatedDetail(restored!);
    }

    private static void AssertPopulatedDetail(SecurityEvidencePathDetailResponse detail)
    {
        detail.PathId.Should().Be(PathId);
        detail.SnapshotId.Should().Be(SnapshotId);
        detail.PathKind.Should().Be("network");
        detail.PathConfidenceBand.Should().Be("high");
        detail.WeakestHopOrdinal.Should().Be(1);
        detail.WeakestHopReason.Should().Be("inferred edge");
        detail.CrownJewelAssertionId.Should().BeNull();
        SecurityEvidencePathHopResponse hop = detail.Hops.Should().ContainSingle().Subject;
        hop.HopOrdinal.Should().Be(1);
        hop.FromNodeLabel.Should().Be("public ip");
        hop.ToNodeLabel.Should().Be("key vault");
        hop.EdgeType.Should().Be("network");
        hop.ProvenanceKind.Should().Be("observed");
        hop.HopConfidenceBand.Should().Be("high");
        hop.EvidenceReference.Should().Be("finding:ingress");
        hop.InferenceSource.Should().BeNull();
        hop.CloudResourceId.Should().BeNull();
        detail.CitingFindingIds.Should().Equal(CitingFindingId);
        detail.WeakestHop.Should().NotBeNull();
        detail.WeakestHop!.HopOrdinal.Should().Be(1);
        detail.WeakestHop.EdgeType.Should().Be("network");
        detail.WeakestHop.HopConfidenceBand.Should().Be("medium");
        detail.WeakestHop.ProvenanceKind.Should().Be("inferred");
        detail.WeakestHop.Reason.Should().Be("inferred edge");
        detail.ExplanationTemplate.Actor.Should().Be("internet");
        detail.ExplanationTemplate.Asset.Should().Be("key vault");
        detail.ExplanationTemplate.ArchitectSentence.Should().Be("internet reaches the key vault");
        detail.ExplanationTemplate.Identity.Should().BeNull();
        SecurityEvidencePathRoutingResponse route = detail.Routing.Should().ContainSingle().Subject;
        route.Role.Should().Be("reader");
        route.DisplayName.Should().Be("ops");
        route.ProvenanceKind.Should().Be("observed");
        route.SourceReference.Should().Be("rbac");
        route.PrincipalId.Should().BeNull();
        // JSON null lists are coalesced to empty, and the omitted authority stays null.
        detail.Hypotheses.Should().NotBeNull().And.BeEmpty();
        detail.RelatedCutPoints.Should().NotBeNull().And.BeEmpty();
        detail.StateAwarePathAuthority.Should().BeNull();
    }
}

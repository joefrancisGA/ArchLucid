using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.InfraEvidence;

[Trait("Category", "Unit")]
public sealed class SecurityEvidenceCutPointSummaryResponseDeserializationTests
{
    private static readonly Guid CutPointId = Guid.Parse("33333333-3333-3333-3333-333333333333");

    private static readonly Guid CollapsedPathId = Guid.Parse("44444444-4444-4444-4444-444444444444");

    private const string PopulatedJson = """
        {
          "cutPointId": "33333333-3333-3333-3333-333333333333",
          "cutOrder": 1,
          "cutKind": "nsg",
          "fromNodeLabel": "public ip",
          "toNodeLabel": "key vault",
          "edgeType": "network",
          "pathsCollapsedCount": 4,
          "operationalCostClass": "low",
          "leverageScore": 0.8,
          "collapsedPathIds": ["44444444-4444-4444-4444-444444444444"],
          "evidenceReferences": ["finding:ingress"],
          "suggestedPatternKey": "close-nsg",
          "explanationSummary": "one rule blocks the public path"
        }
        """;

    [Fact]
    public void Deserialize_null_collapsed_path_ids_yields_empty_list_not_null()
    {
        const string json = """
            {
              "collapsedPathIds": null
            }
            """;

        SecurityEvidenceCutPointSummaryResponse? summary =
            JsonSerializer.Deserialize<SecurityEvidenceCutPointSummaryResponse>(json, ContractJson.Default);

        summary.Should().NotBeNull();
        summary!.CollapsedPathIds.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_null_evidence_references_yields_empty_list_not_null()
    {
        const string json = """
            {
              "evidenceReferences": null
            }
            """;

        SecurityEvidenceCutPointSummaryResponse? summary =
            JsonSerializer.Deserialize<SecurityEvidenceCutPointSummaryResponse>(json, ContractJson.Default);

        summary.Should().NotBeNull();
        summary!.EvidenceReferences.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_omitted_payload_keeps_empty_cut_point_defaults()
    {
        const string json = "{}";

        SecurityEvidenceCutPointSummaryResponse? summary =
            JsonSerializer.Deserialize<SecurityEvidenceCutPointSummaryResponse>(json, ContractJson.Default);

        summary.Should().NotBeNull();
        // Omitted properties never call init setters, so field initializers remain.
        summary!.CutPointId.Should().Be(Guid.Empty);
        summary.CutOrder.Should().Be(0);
        summary.CutKind.Should().BeEmpty();
        summary.FromNodeLabel.Should().BeNull();
        summary.ToNodeLabel.Should().BeNull();
        summary.EdgeType.Should().BeNull();
        summary.PathsCollapsedCount.Should().Be(0);
        summary.OperationalCostClass.Should().BeEmpty();
        summary.LeverageScore.Should().Be(0m);
        summary.CollapsedPathIds.Should().NotBeNull().And.BeEmpty();
        summary.EvidenceReferences.Should().NotBeNull().And.BeEmpty();
        summary.SuggestedPatternKey.Should().BeNull();
        summary.ExplanationSummary.Should().BeEmpty();
    }

    [Fact]
    public void Deserialize_preserves_cut_point_labels_and_lists()
    {
        SecurityEvidenceCutPointSummaryResponse? summary =
            JsonSerializer.Deserialize<SecurityEvidenceCutPointSummaryResponse>(PopulatedJson, ContractJson.Default);

        summary.Should().NotBeNull();
        AssertPopulatedCutPoint(summary!);
    }

    [Fact]
    public void Deserialize_round_trips_cut_point_summary()
    {
        SecurityEvidenceCutPointSummaryResponse? summary =
            JsonSerializer.Deserialize<SecurityEvidenceCutPointSummaryResponse>(PopulatedJson, ContractJson.Default);

        summary.Should().NotBeNull();
        string roundTrip = JsonSerializer.Serialize(summary, ContractJson.Default);
        SecurityEvidenceCutPointSummaryResponse? restored =
            JsonSerializer.Deserialize<SecurityEvidenceCutPointSummaryResponse>(roundTrip, ContractJson.Default);

        restored.Should().NotBeNull();
        AssertPopulatedCutPoint(restored!);
    }

    private static void AssertPopulatedCutPoint(SecurityEvidenceCutPointSummaryResponse summary)
    {
        summary.CutPointId.Should().Be(CutPointId);
        summary.CutOrder.Should().Be(1);
        summary.CutKind.Should().Be("nsg");
        summary.FromNodeLabel.Should().Be("public ip");
        summary.ToNodeLabel.Should().Be("key vault");
        summary.EdgeType.Should().Be("network");
        summary.PathsCollapsedCount.Should().Be(4);
        summary.OperationalCostClass.Should().Be("low");
        summary.LeverageScore.Should().Be(0.8m);
        summary.CollapsedPathIds.Should().Equal(CollapsedPathId);
        summary.EvidenceReferences.Should().Equal("finding:ingress");
        summary.SuggestedPatternKey.Should().Be("close-nsg");
        summary.ExplanationSummary.Should().Be("one rule blocks the public path");
    }
}

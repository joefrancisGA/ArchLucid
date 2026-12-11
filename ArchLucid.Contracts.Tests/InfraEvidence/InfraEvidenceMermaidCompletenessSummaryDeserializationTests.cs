using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.InfraEvidence;

[Trait("Category", "Unit")]
public sealed class InfraEvidenceMermaidCompletenessSummaryDeserializationTests
{
    private const string GapJson = """
        {
          "mode": "network",
          "visibleEdgeCount": 5,
          "hiddenHopsUsedCount": 2,
          "missingClasses": ["nicToSubnet"],
          "collectedClasses": ["inventory-nic-subnet"]
        }
        """;

    [Fact]
    public void Deserialize_null_class_list_properties_yields_empty_lists_not_null()
    {
        const string json = """
            {
              "mode": "full",
              "visibleNodeCount": 0,
              "visibleEdgeCount": 0,
              "connectedComponentCount": 0,
              "hiddenHopsUsedCount": 0,
              "likelyInCollocationEdgeCount": 0,
              "missingClasses": null,
              "collectedClasses": null
            }
            """;

        InfraEvidenceMermaidCompletenessSummary? summary =
            JsonSerializer.Deserialize<InfraEvidenceMermaidCompletenessSummary>(json, ContractJson.Default);

        summary.Should().NotBeNull();
        summary!.Mode.Should().Be("full");
        summary.MissingClasses.Should().NotBeNull().And.BeEmpty();
        summary.CollectedClasses.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_omitted_payload_keeps_empty_summary_defaults()
    {
        const string json = "{}";

        InfraEvidenceMermaidCompletenessSummary? summary =
            JsonSerializer.Deserialize<InfraEvidenceMermaidCompletenessSummary>(json, ContractJson.Default);

        summary.Should().NotBeNull();
        // Omitted properties never call setters, so field initializers remain.
        summary!.Mode.Should().BeEmpty();
        summary.VisibleNodeCount.Should().Be(0);
        summary.VisibleEdgeCount.Should().Be(0);
        summary.ConnectedComponentCount.Should().Be(0);
        summary.HiddenHopsUsedCount.Should().Be(0);
        summary.LikelyInCollocationEdgeCount.Should().Be(0);
        summary.MissingClasses.Should().NotBeNull().And.BeEmpty();
        summary.CollectedClasses.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_keeps_collection_gaps_separate_from_collected_classes_and_hidden_hops()
    {
        InfraEvidenceMermaidCompletenessSummary? summary =
            JsonSerializer.Deserialize<InfraEvidenceMermaidCompletenessSummary>(GapJson, ContractJson.Default);

        summary.Should().NotBeNull();
        AssertCollectionGaps(summary!);
    }

    [Fact]
    public void Deserialize_round_trips_collection_gaps()
    {
        InfraEvidenceMermaidCompletenessSummary? summary =
            JsonSerializer.Deserialize<InfraEvidenceMermaidCompletenessSummary>(GapJson, ContractJson.Default);

        summary.Should().NotBeNull();
        string roundTrip = JsonSerializer.Serialize(summary, ContractJson.Default);
        InfraEvidenceMermaidCompletenessSummary? restored =
            JsonSerializer.Deserialize<InfraEvidenceMermaidCompletenessSummary>(roundTrip, ContractJson.Default);

        restored.Should().NotBeNull();
        AssertCollectionGaps(restored!);
    }

    private static void AssertCollectionGaps(InfraEvidenceMermaidCompletenessSummary summary)
    {
        summary.Mode.Should().Be("network");
        summary.VisibleEdgeCount.Should().Be(5);
        summary.HiddenHopsUsedCount.Should().Be(2);
        // Omitted counters stay at zero, and Default writes those zeros back.
        summary.VisibleNodeCount.Should().Be(0);
        summary.ConnectedComponentCount.Should().Be(0);
        summary.LikelyInCollocationEdgeCount.Should().Be(0);
        summary.MissingClasses.Should().Equal("nicToSubnet");
        summary.CollectedClasses.Should().Equal("inventory-nic-subnet");
    }
}

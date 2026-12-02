using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.InfraEvidence;

[Trait("Category", "Unit")]
public sealed class InfraEvidenceMermaidCompletenessSummaryDeserializationTests
{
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

        InfraEvidenceMermaidCompletenessSummary summary =
            JsonSerializer.Deserialize<InfraEvidenceMermaidCompletenessSummary>(json, ContractJson.CamelCaseCompact)!;

        summary.MissingClasses.Should().NotBeNull().And.BeEmpty();
        summary.CollectedClasses.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_keeps_collection_gaps_separate_from_collected_classes_and_hidden_hops()
    {
        const string json = """
            {
              "mode": "network",
              "visibleEdgeCount": 5,
              "hiddenHopsUsedCount": 2,
              "missingClasses": ["nicToSubnet"],
              "collectedClasses": ["inventory-nic-subnet"]
            }
            """;

        InfraEvidenceMermaidCompletenessSummary summary =
            JsonSerializer.Deserialize<InfraEvidenceMermaidCompletenessSummary>(json, ContractJson.CamelCaseCompact)!;

        summary.Mode.Should().Be("network");
        summary.VisibleEdgeCount.Should().Be(5);
        summary.HiddenHopsUsedCount.Should().Be(2);
        summary.MissingClasses.Should().Equal("nicToSubnet");
        summary.CollectedClasses.Should().Equal("inventory-nic-subnet");
    }
}

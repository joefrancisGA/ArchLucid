using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.InfraEvidence;

[Trait("Category", "Unit")]
public sealed class InfraEvidenceMermaidRenderResponseDeserializationTests
{
    private const string PartitionedJson = """
        {
          "mode": "executive",
          "status": "Partitioned",
          "fallbackArtifacts": [
            { "key": "executive", "label": "Executive", "status": "Succeeded", "nodeCount": 120, "edgeCount": 180 },
            { "key": "network", "label": "Network", "status": "Succeeded", "nodeCount": 90, "edgeCount": 140 }
          ]
        }
        """;

    [Fact]
    public void Deserialize_null_list_properties_yields_empty_lists_not_null()
    {
        const string json = """
            {
              "fallbackArtifacts": null,
              "completenessWarnings": null
            }
            """;

        InfraEvidenceMermaidRenderResponse? response =
            JsonSerializer.Deserialize<InfraEvidenceMermaidRenderResponse>(json, ContractJson.Default);

        response.Should().NotBeNull();
        response!.FallbackArtifacts.Should().NotBeNull().And.BeEmpty();
        response.CompletenessWarnings.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_omitted_payload_keeps_empty_render_defaults()
    {
        const string json = "{}";

        InfraEvidenceMermaidRenderResponse? response =
            JsonSerializer.Deserialize<InfraEvidenceMermaidRenderResponse>(json, ContractJson.Default);

        response.Should().NotBeNull();
        // Omitted properties never call setters, so field initializers remain.
        response!.SnapshotId.Should().Be(Guid.Empty);
        response.Mode.Should().BeEmpty();
        response.FallbackKey.Should().BeNull();
        response.Status.Should().BeEmpty();
        response.Mermaid.Should().BeNull();
        response.FailureReason.Should().BeNull();
        response.Metrics.Should().BeNull();
        response.FallbackArtifacts.Should().NotBeNull().And.BeEmpty();
        response.LayoutSvg.Should().BeNull();
        response.LayoutEngine.Should().BeNull();
        response.CollapseReport.Should().BeNull();
        response.IdentityDiagramHints.Should().BeNull();
        response.CompletenessWarnings.Should().NotBeNull().And.BeEmpty();
        response.CompletenessSummary.Should().BeNull();
        response.ResourceCoverage.Should().BeNull();
    }

    [Fact]
    public void Deserialize_partitioned_render_retains_fallback_choices_with_their_own_status_and_size()
    {
        InfraEvidenceMermaidRenderResponse? response =
            JsonSerializer.Deserialize<InfraEvidenceMermaidRenderResponse>(PartitionedJson, ContractJson.Default);

        response.Should().NotBeNull();
        AssertPartitionedRender(response!);
    }

    [Fact]
    public void Deserialize_round_trips_partitioned_render()
    {
        InfraEvidenceMermaidRenderResponse? response =
            JsonSerializer.Deserialize<InfraEvidenceMermaidRenderResponse>(PartitionedJson, ContractJson.Default);

        response.Should().NotBeNull();
        string roundTrip = JsonSerializer.Serialize(response, ContractJson.Default);
        InfraEvidenceMermaidRenderResponse? restored =
            JsonSerializer.Deserialize<InfraEvidenceMermaidRenderResponse>(roundTrip, ContractJson.Default);

        restored.Should().NotBeNull();
        AssertPartitionedRender(restored!);
    }

    private static void AssertPartitionedRender(InfraEvidenceMermaidRenderResponse response)
    {
        response.Status.Should().Be("Partitioned");
        response.Mode.Should().Be("executive");
        // Omitted fallback key stays null, and Default omits it on the way back out.
        response.FallbackKey.Should().BeNull();
        response.FallbackArtifacts.Select(artifact => artifact.Key).Should().Equal("executive", "network");
        response.FallbackArtifacts[1].Should().BeEquivalentTo(new
        {
            Label = "Network",
            Status = "Succeeded",
            NodeCount = (int?)90,
            EdgeCount = (int?)140,
        });
        response.CompletenessWarnings.Should().NotBeNull().And.BeEmpty();
        response.ResourceCoverage.Should().BeNull();
    }
}

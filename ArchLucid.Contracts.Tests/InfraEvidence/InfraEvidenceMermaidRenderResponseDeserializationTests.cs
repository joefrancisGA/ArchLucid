using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.InfraEvidence;

[Trait("Category", "Unit")]
public sealed class InfraEvidenceMermaidRenderResponseDeserializationTests
{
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
            JsonSerializer.Deserialize<InfraEvidenceMermaidRenderResponse>(json, ContractJson.CamelCaseCompact);

        response.Should().NotBeNull();
        response!.FallbackArtifacts.Should().NotBeNull().And.BeEmpty();
        response.CompletenessWarnings.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_partitioned_render_retains_fallback_choices_with_their_own_status_and_size()
    {
        const string json = """
            {
              "mode": "executive",
              "status": "Partitioned",
              "fallbackArtifacts": [
                { "key": "executive", "label": "Executive", "status": "Succeeded", "nodeCount": 120, "edgeCount": 180 },
                { "key": "network", "label": "Network", "status": "Succeeded", "nodeCount": 90, "edgeCount": 140 }
              ]
            }
            """;

        InfraEvidenceMermaidRenderResponse response =
            JsonSerializer.Deserialize<InfraEvidenceMermaidRenderResponse>(json, ContractJson.CamelCaseCompact)!;

        response.Status.Should().Be("Partitioned");
        response.FallbackKey.Should().BeNull();
        response.FallbackArtifacts.Select(artifact => artifact.Key).Should().Equal("executive", "network");
        response.FallbackArtifacts[1].Should().BeEquivalentTo(new
        {
            Label = "Network",
            Status = "Succeeded",
            NodeCount = (int?)90,
            EdgeCount = (int?)140
        });
    }
}

using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.InfraEvidence;

[Trait("Category", "Unit")]
public sealed class InfraEvidenceMermaidPreviewResponseDeserializationTests
{
    private static readonly Guid SnapshotId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    private const string PopulatedJson = """
        {
          "snapshotId": "11111111-1111-1111-1111-111111111111",
          "modes": [
            {
              "mode": "overview",
              "status": "ready",
              "nodeCount": 4,
              "edgeCount": 3,
              "mermaid": "flowchart LR\nA-->B",
              "fallbackArtifacts": null
            }
          ],
          "completenessWarnings": ["missing subnet"]
        }
        """;

    [Fact]
    public void Deserialize_null_list_properties_yields_empty_lists_not_null()
    {
        const string json = """
            {
              "modes": null,
              "completenessWarnings": null
            }
            """;

        InfraEvidenceMermaidPreviewResponse? response =
            JsonSerializer.Deserialize<InfraEvidenceMermaidPreviewResponse>(json, ContractJson.Default);

        response.Should().NotBeNull();
        response!.Modes.Should().NotBeNull().And.BeEmpty();
        response.CompletenessWarnings.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_omitted_payload_keeps_empty_preview_defaults()
    {
        const string json = "{}";

        InfraEvidenceMermaidPreviewResponse? response =
            JsonSerializer.Deserialize<InfraEvidenceMermaidPreviewResponse>(json, ContractJson.Default);

        response.Should().NotBeNull();
        // Omitted properties never call setters, so field initializers remain.
        response!.SnapshotId.Should().Be(Guid.Empty);
        response.Modes.Should().NotBeNull().And.BeEmpty();
        response.CompletenessWarnings.Should().NotBeNull().And.BeEmpty();
        response.ResourceCoverage.Should().BeNull();
    }

    [Fact]
    public void Deserialize_preserves_mode_preview_and_warning()
    {
        InfraEvidenceMermaidPreviewResponse? response =
            JsonSerializer.Deserialize<InfraEvidenceMermaidPreviewResponse>(PopulatedJson, ContractJson.Default);

        response.Should().NotBeNull();
        AssertPopulatedPreview(response!);
    }

    [Fact]
    public void Deserialize_round_trips_mermaid_preview()
    {
        InfraEvidenceMermaidPreviewResponse? response =
            JsonSerializer.Deserialize<InfraEvidenceMermaidPreviewResponse>(PopulatedJson, ContractJson.Default);

        response.Should().NotBeNull();
        string roundTrip = JsonSerializer.Serialize(response, ContractJson.Default);
        InfraEvidenceMermaidPreviewResponse? restored =
            JsonSerializer.Deserialize<InfraEvidenceMermaidPreviewResponse>(roundTrip, ContractJson.Default);

        restored.Should().NotBeNull();
        AssertPopulatedPreview(restored!);
    }

    private static void AssertPopulatedPreview(InfraEvidenceMermaidPreviewResponse response)
    {
        response.SnapshotId.Should().Be(SnapshotId);
        InfraEvidenceMermaidModePreview mode = response.Modes.Should().ContainSingle().Subject;
        mode.Mode.Should().Be("overview");
        mode.Status.Should().Be("ready");
        mode.NodeCount.Should().Be(4);
        mode.EdgeCount.Should().Be(3);
        mode.Mermaid.Should().Be("flowchart LR\nA-->B");
        // A JSON null fallback list is coalesced to empty.
        mode.FallbackArtifacts.Should().NotBeNull().And.BeEmpty();
        response.CompletenessWarnings.Should().Equal("missing subnet");
        // Omitted coverage stays null, and both Default and WhenWritingNull omit it.
        response.ResourceCoverage.Should().BeNull();
    }
}

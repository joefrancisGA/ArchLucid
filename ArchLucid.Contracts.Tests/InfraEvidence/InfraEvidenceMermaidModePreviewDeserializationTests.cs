using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.InfraEvidence;

[Trait("Category", "Unit")]
public sealed class InfraEvidenceMermaidModePreviewDeserializationTests
{
    private const string PopulatedJson = """
        {
          "mode": "identity",
          "status": "Ready",
          "nodeCount": 12,
          "edgeCount": 0,
          "mermaid": "flowchart LR\n  a-->b",
          "fallbackArtifacts": [
            {
              "key": "full",
              "label": "Full diagram",
              "status": "Ready",
              "nodeCount": 40,
              "edgeCount": 18
            },
            {
              "key": "collapsed",
              "label": "Collapsed diagram",
              "status": "Omitted"
            }
          ]
        }
        """;

    [Fact]
    public void Deserialize_null_fallback_artifacts_yields_empty_list_not_null()
    {
        const string json = """
            {
              "fallbackArtifacts": null
            }
            """;

        InfraEvidenceMermaidModePreview? preview =
            JsonSerializer.Deserialize<InfraEvidenceMermaidModePreview>(json, ContractJson.Default);

        preview.Should().NotBeNull();
        preview!.FallbackArtifacts.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_omitted_payload_keeps_empty_text_zero_counts_and_null_mermaid()
    {
        const string json = "{}";

        InfraEvidenceMermaidModePreview? preview =
            JsonSerializer.Deserialize<InfraEvidenceMermaidModePreview>(json, ContractJson.Default);

        preview.Should().NotBeNull();
        // String initializers stay empty. Omitted numbers stay zero. Omitted mermaid stays null.
        preview!.Mode.Should().BeEmpty();
        preview.Status.Should().BeEmpty();
        preview.NodeCount.Should().Be(0);
        preview.EdgeCount.Should().Be(0);
        preview.Mermaid.Should().BeNull();
        preview.FallbackArtifacts.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_preserves_preview_fields_and_artifact_order()
    {
        InfraEvidenceMermaidModePreview? preview =
            JsonSerializer.Deserialize<InfraEvidenceMermaidModePreview>(PopulatedJson, ContractJson.Default);

        preview.Should().NotBeNull();
        AssertPopulatedPreview(preview!);
    }

    [Fact]
    public void Deserialize_round_trips_preview_fields_and_artifacts()
    {
        InfraEvidenceMermaidModePreview? preview =
            JsonSerializer.Deserialize<InfraEvidenceMermaidModePreview>(PopulatedJson, ContractJson.Default);

        preview.Should().NotBeNull();
        string roundTrip = JsonSerializer.Serialize(preview, ContractJson.Default);
        InfraEvidenceMermaidModePreview? restored =
            JsonSerializer.Deserialize<InfraEvidenceMermaidModePreview>(roundTrip, ContractJson.Default);

        restored.Should().NotBeNull();
        AssertPopulatedPreview(restored!);
        restored.FallbackArtifacts.Should().Equal(preview!.FallbackArtifacts, ArtifactEquals);
    }

    private static void AssertPopulatedPreview(InfraEvidenceMermaidModePreview preview)
    {
        preview.Mode.Should().Be("identity");
        preview.Status.Should().Be("Ready");
        preview.NodeCount.Should().Be(12);
        preview.EdgeCount.Should().Be(0);
        preview.Mermaid.Should().Be("flowchart LR\n  a-->b");
        preview.FallbackArtifacts.Should().HaveCount(2);
        AssertArtifact(preview.FallbackArtifacts[0], "full", "Full diagram", "Ready", 40, 18);
        // Omitted nullable counts stay null on the second artifact.
        AssertArtifact(preview.FallbackArtifacts[1], "collapsed", "Collapsed diagram", "Omitted", null, null);
    }

    private static void AssertArtifact(
        InfraEvidenceMermaidFallbackArtifactSummary artifact,
        string key,
        string label,
        string status,
        int? nodeCount,
        int? edgeCount)
    {
        artifact.Key.Should().Be(key);
        artifact.Label.Should().Be(label);
        artifact.Status.Should().Be(status);
        artifact.NodeCount.Should().Be(nodeCount);
        artifact.EdgeCount.Should().Be(edgeCount);
    }

    private static bool ArtifactEquals(
        InfraEvidenceMermaidFallbackArtifactSummary left,
        InfraEvidenceMermaidFallbackArtifactSummary right)
    {
        return left.Key == right.Key
            && left.Label == right.Label
            && left.Status == right.Status
            && left.NodeCount == right.NodeCount
            && left.EdgeCount == right.EdgeCount;
    }
}

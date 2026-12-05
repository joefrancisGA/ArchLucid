using ArchLucid.ContextIngestion.Diagram;
using ArchLucid.Contracts.Architecture;

using FluentAssertions;

namespace ArchLucid.ContextIngestion.Tests;

[Trait("Suite", "Core")]
public sealed class ArchitectureDiagramModelValidatorTests
{
    [Fact]
    public void ArchLucidDiagramJsonParser_round_trips_valid_model()
    {
        ArchLucidDiagramJsonParser parser = new();
        DiagramSourceReference source = new()
        {
            Name = "diagram.json",
            Format = DiagramSourceFormats.ArchLucidDiagramJson,
            Content =
                """
                {
                  "nodes": [
                    { "id": "api", "label": "API", "kind": "system" }
                  ],
                  "edges": [],
                  "subgraphs": [
                    { "id": "lane-a", "label": "Lane A", "orderKey": 1 }
                  ],
                  "extractionMethod": "StructuredParse",
                  "sourceEvidenceItemId": "evidence-1"
                }
                """,
        };

        DiagramParseResult result = parser.Parse(source);

        result.Warnings.Should().BeEmpty();
        result.Model.Nodes.Should().ContainSingle().Which.Id.Should().Be("api");
        result.Model.Subgraphs.Should().ContainSingle().Which.Id.Should().Be("lane-a");
        result.Model.SourceEvidenceItemId.Should().Be("evidence-1");
    }

    [Fact]
    public void ArchLucidDiagramJsonParser_rejects_garbage_ids()
    {
        ArchLucidDiagramJsonParser parser = new();
        DiagramParseResult result = parser.Parse(new DiagramSourceReference
        {
            Name = "diagram.json",
            Format = DiagramSourceFormats.ArchLucidDiagramJson,
            Content =
                """
                {
                  "nodes": [
                    { "id": "bad id", "label": "Bad" }
                  ],
                  "edges": []
                }
                """,
        });

        result.Warnings.Should().ContainSingle()
            .Which.Should().Contain("invalid");
    }

    [Theory]
    [InlineData("edge-one", false)]
    [InlineData(" EDGE-ONE ", false)]
    [InlineData("edge-two", true)]
    public void ArchLucidDiagramJsonParser_requires_unique_edge_ids(string otherEdgeId, bool valid)
    {
        ArchLucidDiagramJsonParser parser = new();
        DiagramParseResult result = parser.Parse(new DiagramSourceReference
        {
            Name = "diagram.json",
            Format = DiagramSourceFormats.ArchLucidDiagramJson,
            Content = $$"""
                {
                  "nodes":[{"id":"source","kind":"system"},{"id":"target","kind":"system"}],
                  "edges":[{"id":"edge-one","sourceId":"source","targetId":"target","label":"reads"},
                           {"id":"{{otherEdgeId}}","sourceId":"source","targetId":"target","label":"writes"}]
                }
                """,
        });

        if (valid)
        {
            result.Warnings.Should().BeEmpty();
            result.Model.Edges.Should().HaveCount(2);
        }
        else
        {
            result.Warnings.Should().ContainSingle().Which.Should().Contain("edge id").And.Contain("duplicated");
        }
    }

    [Fact]
    public void TryValidate_accepts_kind_not_stored_honesty_copy()
    {
        ArchitectureDiagramModelRecord model = new()
        {
            Nodes =
            [
                new ArchitectureDiagramNodeRecord
                {
                    Id = "api",
                    Label = "API Gateway",
                    Kind = ArchitectureDiagramNodeKinds.KindNotStored,
                },
            ],
        };

        bool valid = ArchitectureDiagramModelValidator.TryValidate(model, out string? failureReason);

        valid.Should().BeTrue();
        failureReason.Should().BeNull();
    }

    [Theory]
    [InlineData("{\"nodes\":[null]}")]
    [InlineData("{\"edges\":[null]}")]
    [InlineData("{\"subgraphs\":[null]}")]
    public void ArchLucidDiagramJsonParser_rejects_null_array_entries(string json)
    {
        ArchLucidDiagramJsonParser parser = new();
        DiagramParseResult result = parser.Parse(new DiagramSourceReference
        {
            Name = "diagram.json",
            Format = DiagramSourceFormats.ArchLucidDiagramJson,
            Content = json,
        });

        result.Warnings.Should().ContainSingle()
            .Which.Should().Contain("null entries");
    }

    [Theory]
    [InlineData("""{"subgraphs":[{"id":"lane","parentSubgraphId":" LANE "}]}""")]
    [InlineData("""{"subgraphs":[{"id":"root"},{"id":"a","parentSubgraphId":"B"},{"id":"b","parentSubgraphId":"c"},{"id":"c","parentSubgraphId":" a "}]}""")]
    public void ArchLucidDiagramJsonParser_rejects_circular_subgraph_parent_links(string json)
    {
        ArchLucidDiagramJsonParser parser = new();
        DiagramParseResult result = parser.Parse(new DiagramSourceReference
        {
            Name = "diagram.json",
            Format = DiagramSourceFormats.ArchLucidDiagramJson,
            Content = json,
        });

        result.Warnings.Should().ContainSingle().Which.Should().Contain("cycle");
    }

    [Fact]
    public void TryValidate_accepts_forward_parent_references_and_shared_ancestors()
    {
        ArchitectureDiagramModelRecord model = new()
        {
            Subgraphs =
            [
                new ArchitectureDiagramSubgraphRecord { Id = "a", ParentSubgraphId = " MIDDLE " },
                new ArchitectureDiagramSubgraphRecord { Id = "b", ParentSubgraphId = "middle" },
                new ArchitectureDiagramSubgraphRecord { Id = "middle", ParentSubgraphId = "ROOT" },
                new ArchitectureDiagramSubgraphRecord { Id = "root" },
                new ArchitectureDiagramSubgraphRecord { Id = "second-root" },
            ],
        };

        ArchitectureDiagramModelValidator.TryValidate(model, out string? failureReason).Should().BeTrue();
        failureReason.Should().BeNull();
    }
}

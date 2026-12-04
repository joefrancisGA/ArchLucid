using ArchLucid.ContextIngestion.Mapping;
using ArchLucid.Contracts.Architecture;
using ArchLucid.KnowledgeGraph;
using ArchLucid.KnowledgeGraph.Diagram;

using FluentAssertions;

namespace ArchLucid.ContextIngestion.Tests;

[Trait("Category", "Unit")]
public sealed class ArchitectureDiagramCanonicalObjectMapperTests
{
    [Fact]
    public void Map_preserves_connections_with_valid_mixed_case_endpoint_references()
    {
        ArchitectureDiagramModelRecord model = new()
        {
            Nodes =
            [
                new ArchitectureDiagramNodeRecord { Id = "api", Label = "API", Kind = ArchitectureDiagramNodeKinds.System },
                new ArchitectureDiagramNodeRecord { Id = "store", Label = "Store", Kind = ArchitectureDiagramNodeKinds.System },
            ],
            Edges =
            [
                new ArchitectureDiagramEdgeRecord { Id = "flow", SourceId = " API ", TargetId = "STORE", Label = "reads" },
            ],
        };

        Assert.True(ArchitectureDiagramModelValidator.TryValidate(model, out string? failureReason), failureReason);
        IReadOnlyList<CanonicalObject> objects = ArchitectureDiagramCanonicalObjectMapper.Map(model, "doc-1", 0.65);

        CanonicalObject source = Assert.Single(objects, node => node.Properties["diagramNodeId"] == "api");
        CanonicalObject target = Assert.Single(objects, node => node.Properties["diagramNodeId"] == "store");
        Assert.Equal($"obj-{target.ObjectId}|reads|inferred|flow", source.Properties.GetValueOrDefault("connectedToNodeIds"));
    }

    [Fact]
    public void Map_resolves_the_declared_subgraph_id_and_label_for_a_valid_padded_reference()
    {
        ArchitectureDiagramModelRecord model = new()
        {
            Nodes =
            [
                new ArchitectureDiagramNodeRecord
                {
                    Id = "api",
                    Label = "API",
                    Kind = ArchitectureDiagramNodeKinds.System,
                    SubgraphId = " lane-a ",
                },
            ],
            Subgraphs =
            [
                new ArchitectureDiagramSubgraphRecord { Id = " Lane-A ", Label = "Application tier" },
            ],
        };

        Assert.True(ArchitectureDiagramModelValidator.TryValidate(model, out string? failureReason), failureReason);
        CanonicalObject node = Assert.Single(ArchitectureDiagramCanonicalObjectMapper.Map(model, "doc-1", 0.65));

        Assert.Equal("Lane-A", node.Properties["diagramSubgraphId"]);
        Assert.Equal("Application tier", node.Properties.GetValueOrDefault("diagramSubgraphLabel"));
    }

    [Fact]
    public void Map_blank_diagram_label_uses_not_stored_copy_and_zero_inference_confidence()
    {
        ArchitectureDiagramModelRecord model = new()
        {
            Nodes =
            [
                new ArchitectureDiagramNodeRecord
                {
                    Id = "/subscriptions/000/resourceGroups/rg/providers/Microsoft.Compute/virtualMachines/vm1",
                    Label = "   ",
                    Kind = ArchitectureDiagramNodeKinds.System,
                    Provenance = ArchitectureDiagramProvenanceKinds.Inferred,
                },
            ],
            ExtractionMethod = DiagramExtractionMethods.StructuredParse,
        };

        IReadOnlyList<CanonicalObject> objects = ArchitectureDiagramCanonicalObjectMapper.Map(
            model,
            "doc-1",
            labelOnlyInferenceConfidence: 0.65);

        objects.Should().ContainSingle();
        CanonicalObject node = objects[0];
        node.Properties["text"].Should().Be(ArchitectureDiagramCanonicalObjectMapper.DiagramNodeLabelNotStoredCopy);
        node.Properties["diagramNodeLabelStored"].Should().Be("false");
        node.Properties["inferenceConfidence"].Should().Be("0");
        node.Properties["labelOnlyInferenceConfidence"].Should().Contain("was not applied");
    }

    [Fact]
    public void Map_inferred_label_stores_label_only_inference_confidence()
    {
        ArchitectureDiagramModelRecord model = new()
        {
            Nodes =
            [
                new ArchitectureDiagramNodeRecord
                {
                    Id = "api",
                    Label = "API",
                    Kind = ArchitectureDiagramNodeKinds.System,
                    Provenance = ArchitectureDiagramProvenanceKinds.Inferred,
                },
            ],
            ExtractionMethod = DiagramExtractionMethods.StructuredParse,
        };

        IReadOnlyList<CanonicalObject> objects = ArchitectureDiagramCanonicalObjectMapper.Map(
            model,
            "doc-2",
            labelOnlyInferenceConfidence: 0.5);

        objects[0].Properties["inferenceConfidence"].Should().Be("0.5");
        objects[0].Properties["labelOnlyInferenceConfidence"].Should().Be("0.5");
        objects[0].Properties["diagramNodeLabelStored"].Should().Be("true");
    }
}

using System.Text.Json;

using ArchLucid.ContextIngestion.Diagram;
using ArchLucid.Contracts.Architecture;

namespace ArchLucid.ContextIngestion.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class DiagramEvidenceInputTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Draw_io_explicit_vertex_labels_and_inference_do_not_depend_on_edge_order(bool edgeFirst)
    {
        const string vertices = """
            <mxCell id="a" value="Customer" vertex="1"/>
            <mxCell id="a" value="Later duplicate" vertex="1"/>
            <mxCell id="b" value="Partner system" vertex="1"/>
            """;
        const string edge = """<mxCell id="e" value="orders" edge="1" source="a" target="b"/>""";
        string cells = edgeFirst ? edge + vertices : vertices + edge;
        DiagramParseResult result = new DrawIoXmlDiagramSourceParser().Parse(new DiagramSourceReference
        {
            Name = "orders.drawio",
            Format = DiagramSourceFormats.DrawIoXml,
            Content = $"<mxGraphModel><root>{cells}</root></mxGraphModel>",
        });

        Assert.Empty(result.Warnings);
        Assert.Collection(result.Model.Nodes,
            node =>
            {
                Assert.Equal("a", node.Id);
                Assert.Equal("Customer", node.Label);
                Assert.Equal(ArchitectureDiagramNodeKinds.User, node.Kind);
            },
            node =>
            {
                Assert.Equal("b", node.Id);
                Assert.Equal("Partner system", node.Label);
                Assert.Equal(ArchitectureDiagramNodeKinds.External, node.Kind);
            });
        ArchitectureDiagramEdgeRecord flow = Assert.Single(result.Model.Edges);
        Assert.Equal("a", flow.SourceId);
        Assert.Equal("b", flow.TargetId);
        Assert.Equal("orders", flow.Label);
    }

    [Fact]
    public void Draw_io_keeps_placeholders_for_unlabeled_edge_endpoints()
    {
        DiagramParseResult result = new DrawIoXmlDiagramSourceParser().Parse(new DiagramSourceReference
        {
            Name = "orders.drawio",
            Format = DiagramSourceFormats.DrawIoXml,
            Content = """<mxGraphModel><root><mxCell id="e" edge="1" source="one" target="two"/></root></mxGraphModel>""",
        });
        Assert.Equal(new[] { "one", "two" }, result.Model.Nodes.Select(node => node.Label));
        Assert.Single(result.Model.Edges);
    }

    [Theory]
    [InlineData("""{"Nodes":[null],"Edges":[]}""")]
    [InlineData("""{"Nodes":[{"Id":"a","Label":"Example"}],"Edges":[null]}""")]
    public void Vision_model_null_items_return_a_useful_validation_failure(string json)
    {
        ArchitectureDiagramModelRecord? model = JsonSerializer.Deserialize<ArchitectureDiagramModelRecord>(json);
        Assert.NotNull(model);

        Assert.False(VisionDiagramModelValidator.TryValidate(model, out string? reason));
        Assert.NotNull(reason);
        Assert.Contains("null", reason, StringComparison.OrdinalIgnoreCase);
    }
}

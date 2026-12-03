using ArchLucid.ArtifactSynthesis.Mermaid;
using ArchLucid.Contracts.Persistence.Graph;
using ArchLucid.KnowledgeGraph;

namespace ArchLucid.ArtifactSynthesis.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class InventoryDiagramGraphPeelFilterTests
{
    [Fact]
    public void Filter_keeps_only_edges_with_both_endpoints_visible()
    {
        const string removedType = "Microsoft.Network/networkInterfaces";
        const string retainedType = "Microsoft.Compute/virtualMachines";

        GraphSnapshot source = new()
        {
            Nodes =
            [
                Resource("left", retainedType),
                Resource("hidden", removedType),
                Resource("right", retainedType),
            ],
            Edges =
            [
                Connection("retained", "left", "right"),
                Connection("removed-destination", "left", "hidden"),
                Connection("removed-source", "hidden", "right"),
            ],
        };

        GraphSnapshot filtered = InventoryDiagramGraphPeelFilter.Filter(
            source, new HashSet<string>(StringComparer.OrdinalIgnoreCase) { removedType });

        Assert.Equal(["left", "right"], filtered.Nodes.Select(node => node.NodeId));
        GraphEdge retained = Assert.Single(filtered.Edges);
        Assert.Equal("retained", retained.EdgeId);
        Assert.Equal("left", retained.FromNodeId);
        Assert.Equal("right", retained.ToNodeId);
        Assert.Equal(3, source.Nodes.Count);
        Assert.Equal(3, source.Edges.Count);
    }

    private static GraphNode Resource(string nodeId, string resourceType) => new()
    {
        NodeId = nodeId,
        NodeType = GraphNodeTypes.TopologyResource,
        Properties = new Dictionary<string, string> { ["arm.type"] = resourceType },
    };

    private static GraphEdge Connection(string edgeId, string from, string to) => new()
    {
        EdgeId = edgeId,
        FromNodeId = from,
        ToNodeId = to,
        EdgeType = GraphEdgeTypes.ConnectsTo,
        Weight = 1,
    };

    [Fact]
    public void Filter_preserves_provenance_of_the_source_snapshot()
    {
        GraphSnapshot source = new()
        {
            SchemaVersion = 2,
            GraphSnapshotId = Guid.Parse("00000000-0000-0000-0000-000000000001"),
            ContextSnapshotId = Guid.Parse("00000000-0000-0000-0000-000000000002"),
            RunId = Guid.Parse("00000000-0000-0000-0000-000000000003"),
            CreatedUtc = new DateTime(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc),
            Warnings = ["inventory sample incomplete"],
        };

        GraphSnapshot filtered = InventoryDiagramGraphPeelFilter.Filter(
            source,
            new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Microsoft.Network/networkInterfaces" });

        Assert.NotSame(source, filtered);
        Assert.Equal(source.SchemaVersion, filtered.SchemaVersion);
        Assert.Equal(source.GraphSnapshotId, filtered.GraphSnapshotId);
        Assert.Equal(source.ContextSnapshotId, filtered.ContextSnapshotId);
        Assert.Equal(source.RunId, filtered.RunId);
        Assert.Equal(source.CreatedUtc, filtered.CreatedUtc);
        Assert.Equal(source.Warnings.AsEnumerable(), filtered.Warnings);
    }
}

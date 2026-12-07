using ArchLucid.ArtifactSynthesis.Compilers;
using ArchLucid.ArtifactSynthesis.Models;

using FluentAssertions;

namespace ArchLucid.ArtifactSynthesis.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class DiagramVisiblePathFinderTests
{
    [Fact]
    public void TryFindShortestPath_owner_shape_triple_uses_visible_peering_chain()
    {
        List<string> nodeIds = ["vnet-a", "vnet-b", "vnet-c"];
        List<DiagramEdge> edges =
        [
            new() { FromNodeId = "vnet-a", ToNodeId = "vnet-b", Label = "peering" },
            new() { FromNodeId = "vnet-b", ToNodeId = "vnet-c", Label = "peering" },
            new() { FromNodeId = "vnet-a", ToNodeId = "vnet-c", Label = "layout", IsLayoutOnly = true },
        ];

        DiagramVisiblePathResult? path = DiagramVisiblePathFinder.TryFindShortestPath(
            nodeIds,
            edges,
            "vnet-a",
            "vnet-c");

        path.Should().NotBeNull();
        path!.NodeIds.Should().Equal("vnet-a", "vnet-b", "vnet-c");
        path.EdgeKeys.Should().HaveCount(2);
        path.EdgeKeys.Should().Contain(DiagramVisiblePathFinder.FormatEdgeKey("vnet-a", "vnet-b"));
        path.EdgeKeys.Should().Contain(DiagramVisiblePathFinder.FormatEdgeKey("vnet-b", "vnet-c"));
    }

    [Fact]
    public void TryFindShortestPath_disconnected_endpoints_returns_null()
    {
        List<string> nodeIds = ["vnet-a", "vnet-b", "vnet-c"];
        List<DiagramEdge> edges =
        [
            new() { FromNodeId = "vnet-a", ToNodeId = "vnet-b", Label = "peering" },
        ];

        DiagramVisiblePathFinder.TryFindShortestPath(nodeIds, edges, "vnet-a", "vnet-c").Should().BeNull();
    }

    [Fact]
    public void TryFindShortestPath_missing_endpoint_returns_null()
    {
        List<string> nodeIds = ["vnet-a", "vnet-b"];
        List<DiagramEdge> edges =
        [
            new() { FromNodeId = "vnet-a", ToNodeId = "vnet-b", Label = "peering" },
        ];

        DiagramVisiblePathFinder.TryFindShortestPath(nodeIds, edges, "vnet-a", "missing").Should().BeNull();
        DiagramVisiblePathFinder.TryFindShortestPath(nodeIds, edges, "", "vnet-b").Should().BeNull();
    }

    [Fact]
    public void TryFindShortestPath_layout_only_edge_is_not_traversed()
    {
        List<string> nodeIds = ["vnet-a", "vnet-c"];
        List<DiagramEdge> edges =
        [
            new() { FromNodeId = "vnet-a", ToNodeId = "vnet-c", Label = "layout", IsLayoutOnly = true },
        ];

        DiagramVisiblePathFinder.TryFindShortestPath(nodeIds, edges, "vnet-a", "vnet-c").Should().BeNull();
    }
}
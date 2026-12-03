using ArchLucid.Core.Persistence.Graph;
using ArchLucid.KnowledgeGraph.Models;
using ArchLucid.KnowledgeGraph.Services;

using FluentAssertions;

namespace ArchLucid.KnowledgeGraph.Tests;
[Trait("Category", "Unit")]

public sealed class GraphSnapshotPaginationTests
{
    [Fact]
    public void CreatePage_FirstPage_InducesEdgesOnlyWithinPage()
    {
        GraphSnapshot snapshot = new()
        {
            Nodes =
            [
                new GraphNode { NodeId = "a", NodeType = "t", Label = "A" },
                new GraphNode { NodeId = "b", NodeType = "t", Label = "B" },
                new GraphNode { NodeId = "c", NodeType = "t", Label = "C" }
            ],
            Edges =
            [
                new GraphEdge { EdgeId = "e1", FromNodeId = "a", ToNodeId = "b", EdgeType = "calls" },
                new GraphEdge { EdgeId = "e2", FromNodeId = "b", ToNodeId = "c", EdgeType = "calls" }
            ]
        };

        GraphSnapshotNodesPage page = ArchLucid.Core.Persistence.Graph.GraphSnapshotPagination.CreatePage(snapshot, 1, 2);

        page.TotalNodes.Should().Be(3);
        page.Nodes.Should().HaveCount(2);
        page.Nodes[0].NodeId.Should().Be("a");
        page.Nodes[1].NodeId.Should().Be("b");
        page.Edges.Should().ContainSingle();
        page.Edges[0].FromNodeId.Should().Be("a");
        page.Edges[0].ToNodeId.Should().Be("b");
        page.HasMore.Should().BeTrue();
    }

    [Fact]
    public void CreatePage_LastPage_HasMoreFalse()
    {
        GraphSnapshot snapshot = new() { Nodes = [new GraphNode { NodeId = "x", NodeType = "t", Label = "X" }] };

        GraphSnapshotNodesPage page = ArchLucid.Core.Persistence.Graph.GraphSnapshotPagination.CreatePage(snapshot, 1, 50);

        page.HasMore.Should().BeFalse();
        page.TotalNodes.Should().Be(1);
    }

    [Fact]
    public void CreatePage_retains_edges_when_endpoint_casing_differs_from_node_id()
    {
        GraphSnapshot snapshot = new()
        {
            Nodes =
            [
                new GraphNode { NodeId = "n0", NodeType = "t", Label = "0" },
                new GraphNode { NodeId = "n1", NodeType = "t", Label = "1" },
            ],
            Edges =
            [
                new GraphEdge { EdgeId = "e", FromNodeId = "N0", ToNodeId = "n1", EdgeType = "calls" },
            ],
        };

        GraphSnapshotNodesPage page = ArchLucid.Core.Persistence.Graph.GraphSnapshotPagination.CreatePage(snapshot, 1, 2);

        page.Edges.Should().ContainSingle();
        page.Edges[0].FromNodeId.Should().Be("N0");
        page.Edges[0].ToNodeId.Should().Be("n1");
    }

    [Fact]
    public void CreatePage_retains_valid_edges_with_padded_endpoint_ids_but_excludes_cross_page_edges()
    {
        GraphSnapshot snapshot = new()
        {
            Nodes =
            [
                new GraphNode { NodeId = " a ", NodeType = "Service", Label = "Source" },
                new GraphNode { NodeId = "b", NodeType = "Service", Label = "Target" },
                new GraphNode { NodeId = "c", NodeType = "Service", Label = "Other page" },
            ],
            Edges =
            [
                new GraphEdge { EdgeId = "inside", FromNodeId = "A", ToNodeId = " B ", EdgeType = "calls" },
                new GraphEdge { EdgeId = "outside", FromNodeId = "a", ToNodeId = " C ", EdgeType = "calls" },
            ],
        };
        new GraphValidator().Validate(snapshot);

        GraphSnapshotNodesPage page = ArchLucid.Core.Persistence.Graph.GraphSnapshotPagination.CreatePage(snapshot, 1, 2);

        page.Nodes.Select(static node => node.NodeId).Should().Equal(" a ", "b");
        GraphEdge edge = page.Edges.Should().ContainSingle().Subject;
        edge.EdgeId.Should().Be("inside");
        edge.FromNodeId.Should().Be("A");
        edge.ToNodeId.Should().Be(" B ");
        page.HasMore.Should().BeTrue();
    }
}

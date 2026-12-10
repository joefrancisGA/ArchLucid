using ArchLucid.Contracts.Persistence.Graph;
using ArchLucid.Core.Persistence.Graph;
using ArchLucid.Core.Persistence.Ports;
using ArchLucid.Core.Persistence.Serialization;

using FluentAssertions;

namespace ArchLucid.Persistence.Tests;

[Trait("Category", "Unit")]
public sealed class GlobalUsingsPersistenceGraphGuardTests
{
    [Fact]
    public void Graph_contract_aliases_resolve_to_persistence_graph_types()
    {
        typeof(GraphBuildResult).Should().Be(typeof(ArchLucid.Contracts.Persistence.Graph.GraphBuildResult));
        typeof(GraphEdge).Should().Be(typeof(ArchLucid.Contracts.Persistence.Graph.GraphEdge));
        typeof(GraphNode).Should().Be(typeof(ArchLucid.Contracts.Persistence.Graph.GraphNode));
        typeof(GraphSnapshot).Should().Be(typeof(ArchLucid.Contracts.Persistence.Graph.GraphSnapshot));
        typeof(GraphSnapshotIndexedEdge).Should().Be(typeof(ArchLucid.Contracts.Persistence.Graph.GraphSnapshotIndexedEdge));
    }

    [Fact]
    public void Graph_service_and_serialization_aliases_resolve_to_core_types()
    {
        typeof(GraphSnapshotResolutionResult).Should()
            .Be(typeof(ArchLucid.Core.Persistence.Graph.GraphSnapshotResolutionResult));
        typeof(GraphSnapshotReuseEvaluator).Should().Be(typeof(ArchLucid.Core.Persistence.Graph.GraphSnapshotReuseEvaluator));
        typeof(GraphEdgeJsonConverter).Should().Be(typeof(ArchLucid.Core.Persistence.Serialization.GraphEdgeJsonConverter));
        typeof(GraphJsonSerialization).Should().Be(typeof(ArchLucid.Core.Persistence.Serialization.GraphJsonSerialization));
        typeof(GraphNodeJsonConverter).Should().Be(typeof(ArchLucid.Core.Persistence.Serialization.GraphNodeJsonConverter));
        typeof(IGraphSnapshotProjectionCache).Should().Be(typeof(ArchLucid.Core.Persistence.Ports.IGraphSnapshotProjectionCache));
        typeof(IGraphSnapshotRepository).Should().Be(typeof(ArchLucid.Core.Persistence.Ports.IGraphSnapshotRepository));
        typeof(IKnowledgeGraphService).Should().Be(typeof(ArchLucid.Core.Persistence.Ports.IKnowledgeGraphService));
    }
}
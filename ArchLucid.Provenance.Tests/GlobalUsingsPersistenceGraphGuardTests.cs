using ArchLucid.Contracts.Persistence.Graph;

using FluentAssertions;

namespace ArchLucid.Provenance.Tests;

[Trait("Category", "Unit")]
public sealed class GlobalUsingsPersistenceGraphGuardTests
{
    [Fact]
    public void Graph_model_aliases_resolve_to_contract_types()
    {
        typeof(GraphBuildResult).Should().Be(typeof(ArchLucid.Contracts.Persistence.Graph.GraphBuildResult));
        typeof(GraphEdge).Should().Be(typeof(ArchLucid.Contracts.Persistence.Graph.GraphEdge));
        typeof(GraphNode).Should().Be(typeof(ArchLucid.Contracts.Persistence.Graph.GraphNode));
        typeof(GraphSnapshot).Should().Be(typeof(ArchLucid.Contracts.Persistence.Graph.GraphSnapshot));
        typeof(GraphSnapshotIndexedEdge).Should().Be(typeof(ArchLucid.Contracts.Persistence.Graph.GraphSnapshotIndexedEdge));
    }
}
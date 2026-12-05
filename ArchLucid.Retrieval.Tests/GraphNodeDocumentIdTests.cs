using ArchLucid.Retrieval.Graph;

namespace ArchLucid.Retrieval.Tests;

[Trait("Category", "Unit")]
public sealed class GraphNodeDocumentIdTests
{
    [Fact]
    public void Missing_snapshot_component_is_not_a_graph_document()
    {
        string documentId = string.Join("-", "graph", "node", "example");

        Assert.False(KnowledgeGraphNodeEmbeddingTextComposer.TryParseGraphSnapshotId(documentId, out Guid parsed));
        Assert.Equal(Guid.Empty, parsed);
    }

    [Fact]
    public void Graph_document_ids_still_round_trip_for_a_node_label_containing_the_separator()
    {
        Guid snapshotId = Guid.NewGuid();
        string documentId = KnowledgeGraphNodeEmbeddingTextComposer.BuildDocumentId(snapshotId, "primary-node-example");

        Assert.True(KnowledgeGraphNodeEmbeddingTextComposer.TryParseGraphSnapshotId(documentId.ToUpperInvariant(), out Guid parsed));
        Assert.Equal(snapshotId, parsed);
    }
}

using ArchLucid.Provenance.Services;

namespace ArchLucid.Provenance.Tests;

[Trait("Category", "Unit")]
public sealed class ProvenanceGraphViewEdgeIdentityTests
{
    [Fact]
    public void Preserves_parallel_edge_ids_and_leaves_missing_ids_optional()
    {
        Guid source = Guid.NewGuid();
        Guid target = Guid.NewGuid();
        Guid first = Guid.NewGuid();
        Guid second = Guid.NewGuid();
        DecisionProvenanceGraph graph = new()
        {
            Edges = new[] { first, second, Guid.Empty }.Select(id => new ProvenanceEdge
            {
                Id = id, FromNodeId = source, ToNodeId = target, Type = ProvenanceEdgeType.SupportedBy,
            }).ToList(),
        };

        GraphViewModel view = ProvenanceGraphViewMapper.ToViewModel(graph);

        Assert.Equal(new string?[] { first.ToString("D"), second.ToString("D"), null }, view.Edges.Select(e => e.Id));
        Assert.All(view.Edges, e => Assert.Equal(source.ToString("D"), e.Source));
    }
}

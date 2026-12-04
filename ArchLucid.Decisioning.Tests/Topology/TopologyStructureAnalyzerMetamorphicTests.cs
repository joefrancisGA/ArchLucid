using ArchLucid.Decisioning.Analysis;
using ArchLucid.Decisioning.Findings.Factories;
using ArchLucid.Decisioning.Models;
using ArchLucid.KnowledgeGraph;
using ArchLucid.KnowledgeGraph.Models;

using FluentAssertions;

using FsCheck.Xunit;

namespace ArchLucid.Decisioning.Tests.Topology;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class TopologyStructureAnalyzerMetamorphicTests
{
    [Property(Arbitrary = [typeof(TopologyAnalyzerMetamorphicGraphArbitrary)], MaxTest = 80)]
    public void Relabeling_node_ids_preserves_structure_gap_codes(GraphSnapshot graph)
    {
        IReadOnlyList<string> before = GapCodes(TopologyStructureAnalyzer.Analyze(graph));
        GraphSnapshot relabeled = TopologyAnalyzerMetamorphicGraphBuilder.RelabelNodes(graph, "m-");

        IReadOnlyList<string> after = GapCodes(TopologyStructureAnalyzer.Analyze(relabeled));

        after.Should().BeEquivalentTo(before);
    }

    [Fact]
    public void Adding_isolated_compute_does_not_remove_existing_structure_gaps()
    {
        GraphSnapshot graph = TopologyAnalyzerMetamorphicGraphBuilder.BuildComputeWithoutNetworkAnchor();
        IReadOnlyList<string> before = GapCodes(TopologyStructureAnalyzer.Analyze(graph));

        GraphSnapshot expanded = TopologyAnalyzerMetamorphicGraphBuilder.AddIsolatedNode(
            graph,
            TopologyAnalyzerMetamorphicGraphBuilder.IsolatedComputeNode("cmp-extra", "worker"));

        IReadOnlyList<string> after = GapCodes(TopologyStructureAnalyzer.Analyze(expanded));

        after.Should().Contain(before);
    }

    [Theory]
    [InlineData("net-1", "cmp-1", false)]
    [InlineData("cmp-1", "net-1", true)]
    public void Only_network_to_compute_containment_clears_the_structure_gap(
        string fromNodeId,
        string toNodeId,
        bool expectGap)
    {
        GraphSnapshot graph = TopologyAnalyzerMetamorphicGraphBuilder.BuildCoverageBaseline();
        graph.Edges.Add(new GraphEdge
        {
            EdgeId = "containment",
            FromNodeId = fromNodeId,
            ToNodeId = toNodeId,
            EdgeType = GraphEdgeTypes.ContainsResource,
        });

        IReadOnlyList<TopologyStructureGap> gaps = TopologyStructureAnalyzer.Analyze(graph);

        if (expectGap)
        {
            TopologyStructureGap gap = gaps.Should().ContainSingle().Which;
            gap.GapCode.Should().Be("compute-not-contained-in-network");
            gap.RelatedNodeIds.Should().BeEquivalentTo("cmp-1", "net-1");
        }
        else
        {
            gaps.Should().BeEmpty();
        }
    }

    private static IReadOnlyList<string> GapCodes(IReadOnlyList<TopologyStructureGap> gaps) =>
        gaps.Select(static g => g.GapCode).OrderBy(static c => c, StringComparer.Ordinal).ToList();
}

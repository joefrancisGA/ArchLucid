using ArchLucid.Decisioning.Analysis;
using ArchLucid.KnowledgeGraph;

namespace ArchLucid.Decisioning.Tests;

[Trait("Category", "Unit")]
public sealed class PolicyCoverageApplicabilityTests
{
    [Fact]
    public void AnalyzePolicy_counts_only_policy_edges_to_topology_resources()
    {
        var graph = new GraphSnapshot
        {
            Nodes =
            [
                Node("policy", GraphNodeTypes.PolicyControl, "Change policy"),
                Node("resource-a", GraphNodeTypes.TopologyResource, "Covered resource"),
                Node("resource-b", GraphNodeTypes.TopologyResource, "Uncovered resource"),
                Node("requirement", GraphNodeTypes.Requirement, "Availability")
            ],
            Edges =
            [
                AppliesTo("policy", "resource-a", 1),
                AppliesTo("resource-a", "resource-b", 1),
                AppliesTo("policy", "requirement", 1),
                AppliesTo("policy", "resource-b", 0.05)
            ]
        };

        PolicyCoverageResult result = new GraphCoverageAnalyzer().AnalyzePolicy(graph);

        Assert.Equal(1, result.PolicyNodeCount);
        Assert.Equal(1, result.PolicyApplicabilityEdgeCount);
        Assert.Equal("Uncovered resource", Assert.Single(result.UncoveredResources));
    }

    private static GraphNode Node(string id, string type, string label) =>
        new() { NodeId = id, NodeType = type, Label = label };

    private static GraphEdge AppliesTo(string from, string to, double weight) =>
        new() { FromNodeId = from, ToNodeId = to, EdgeType = GraphEdgeTypes.AppliesTo, Weight = weight };
}

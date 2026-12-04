using ArchLucid.Decisioning.Analysis;
using ArchLucid.KnowledgeGraph;
using ArchLucid.KnowledgeGraph.Models;

using FluentAssertions;

namespace ArchLucid.Decisioning.Tests;

[Trait("Category", "Unit")]
public sealed class RequirementTraceabilityAnalyzerTests
{
    [Fact]
    public void Analyze_WhenRequirementHasNoTopologyLink_EmitsGap()
    {
        GraphSnapshot graph = new()
        {
            Nodes =
            [
                new GraphNode
                {
                    NodeId = "req-1",
                    NodeType = GraphNodeTypes.Requirement,
                    Label = "REQ-1",
                    Properties = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                    {
                        ["text"] = "Expose HTTPS API"
                    }
                }
            ]
        };

        IReadOnlyList<RequirementTraceabilityGap> gaps = RequirementTraceabilityAnalyzer.Analyze(graph);

        gaps.Should().ContainSingle(g => g.GapCode == "requirement-without-topology-link");
    }

    [Fact]
    public void Analyze_WhenRequirementLinkedToTopology_DoesNotEmitTopologyLinkGap()
    {
        GraphSnapshot graph = new()
        {
            Nodes =
            [
                new GraphNode
                {
                    NodeId = "req-1",
                    NodeType = GraphNodeTypes.Requirement,
                    Label = "REQ-1",
                    Properties = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                    {
                        ["text"] = "Expose HTTPS API"
                    }
                },
                new GraphNode
                {
                    NodeId = "cmp-1",
                    NodeType = GraphNodeTypes.TopologyResource,
                    Label = "api",
                    Category = GraphTopologyCategories.Compute,
                    Properties = new()
                }
            ],
            Edges =
            [
                new GraphEdge
                {
                    EdgeId = "e1",
                    EdgeType = GraphEdgeTypes.RelatesTo,
                    FromNodeId = "req-1",
                    ToNodeId = "cmp-1",
                    Weight = 1
                }
            ]
        };

        RequirementTraceabilityAnalyzer.Analyze(graph)
            .Should().NotContain(g => g.GapCode == "requirement-without-topology-link");
    }

    [Fact]
    public void Analyze_reports_one_duplicate_gap_for_two_labels_differing_only_by_case()
    {
        GraphSnapshot graph = new()
        {
            Nodes =
            [
                new GraphNode { NodeId = "req-1", NodeType = GraphNodeTypes.Requirement, Label = "Availability" },
                new GraphNode { NodeId = "req-2", NodeType = GraphNodeTypes.Requirement, Label = "availability" },
                new GraphNode { NodeId = "req-3", NodeType = GraphNodeTypes.Requirement, Label = "Latency" },
                new GraphNode { NodeId = "req-4", NodeType = GraphNodeTypes.Requirement, Label = " " },
                new GraphNode { NodeId = "req-5", NodeType = GraphNodeTypes.Requirement, Label = " " },
            ],
        };

        RequirementTraceabilityGap duplicate = RequirementTraceabilityAnalyzer.Analyze(graph)
            .Should().ContainSingle(g => g.GapCode == "duplicate-requirement-label").Subject;

        duplicate.RelatedNodeIds.Should().BeEquivalentTo(["req-1", "req-2"]);
    }

    [Fact]
    public void Analyze_blank_requirement_label_uses_not_stored_copy_in_gap_title()
    {
        GraphSnapshot graph = new()
        {
            Nodes =
            [
                new GraphNode
                {
                    NodeId = "req-1",
                    NodeType = GraphNodeTypes.Requirement,
                    Label = "",
                    Properties = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase),
                },
            ],
        };

        RequirementTraceabilityGap gap = RequirementTraceabilityAnalyzer.Analyze(graph)
            .Should()
            .ContainSingle(g => g.GapCode == "requirement-without-topology-link")
            .Subject;

        gap.Title.Should().Contain("Graph node label was not stored.");
    }
}

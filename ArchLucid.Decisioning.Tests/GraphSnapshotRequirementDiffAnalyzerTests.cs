using ArchLucid.Decisioning.Analysis;
using ArchLucid.KnowledgeGraph;
using ArchLucid.KnowledgeGraph.Models;

using FluentAssertions;

namespace ArchLucid.Decisioning.Tests;

[Trait("Category", "Unit")]
public sealed class GraphSnapshotRequirementDiffAnalyzerTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AnalyzeNameDelta_ignores_outer_whitespace_regardless_of_baseline_source(bool usePriorGraph)
    {
        GraphSnapshot current = new()
        {
            Nodes =
            [
                new GraphNode
                {
                    NodeId = "context",
                    NodeType = GraphNodeTypes.ContextSnapshot,
                    Properties = new() { [ContextGraphPropertyKeys.PriorRequirementNames] = "Availability" }
                },
                Requirement("req-a", "  availability  "),
                Requirement("req-b", "Availability")
            ]
        };
        GraphSnapshot? prior = usePriorGraph
            ? new GraphSnapshot { Nodes = [Requirement("prior-req-a", " Availability ")] }
            : null;

        RequirementNameDiffResult result = GraphSnapshotRequirementDiffAnalyzer.AnalyzeNameDelta(current, prior);

        result.CurrentRequirementNames.Should().ContainSingle().Which.Should().Be("availability");
        result.PriorRequirementNames.Should().ContainSingle().Which.Should().Be("Availability");
        result.AddedRequirementNames.Should().BeEmpty();
        result.RemovedRequirementNames.Should().BeEmpty();
    }

    private static GraphNode Requirement(string id, string label) =>
        new() { NodeId = id, NodeType = GraphNodeTypes.Requirement, Label = label };

    [Fact]
    public void AnalyzeNameDelta_WhenPriorRequirementNamesPresent_ReportsAddedAndRemoved()
    {
        GraphSnapshot graph = new()
        {
            Nodes =
            [
                new GraphNode
                {
                    NodeId = "context-1",
                    NodeType = GraphNodeTypes.ContextSnapshot,
                    Label = "context",
                    Properties = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                    {
                        [ContextGraphPropertyKeys.PriorRequirementNames] = "availability|encryption|retention"
                    }
                },
                new GraphNode
                {
                    NodeId = "req-1",
                    NodeType = GraphNodeTypes.Requirement,
                    Label = "availability",
                    Properties = new()
                },
                new GraphNode
                {
                    NodeId = "req-2",
                    NodeType = GraphNodeTypes.Requirement,
                    Label = "observability",
                    Properties = new()
                }
            ]
        };

        RequirementNameDiffResult diff = GraphSnapshotRequirementDiffAnalyzer.AnalyzeNameDelta(graph);

        diff.RemovedRequirementNames.Should().Contain("encryption");
        diff.RemovedRequirementNames.Should().Contain("retention");
        diff.AddedRequirementNames.Should().Contain("observability");
    }
}

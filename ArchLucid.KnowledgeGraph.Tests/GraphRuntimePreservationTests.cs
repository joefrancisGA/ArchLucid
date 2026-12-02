using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Persistence.Context;
using ArchLucid.KnowledgeGraph.Builders;
using ArchLucid.KnowledgeGraph.Configuration;
using ArchLucid.KnowledgeGraph.Diagram;
using ArchLucid.KnowledgeGraph.Inference;
using ArchLucid.KnowledgeGraph.Interfaces;
using ArchLucid.KnowledgeGraph.Mapping;
using ArchLucid.KnowledgeGraph.Materialization;
using ArchLucid.KnowledgeGraph.Models;
using ArchLucid.KnowledgeGraph.Services;

using Microsoft.Extensions.Options;

using Moq;

namespace ArchLucid.KnowledgeGraph.Tests;

[Trait("Category", "Unit")]
public sealed class GraphRuntimePreservationTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Cancellation_in_the_last_stage_is_not_a_failure_or_success(bool throwsInStage)
    {
        using CancellationTokenSource cancellation = new();
        GraphMaterializationPipeline pipeline = new(
            [new Stage(token =>
            {
                cancellation.Cancel();
                return throwsInStage ? Task.FromCanceled(token) : Task.CompletedTask;
            })]);
        GraphMaterializationContext context = new(new ContextSnapshot(), []);

        OperationCanceledException error = await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => pipeline.RunAsync(context, cancellation.Token));

        Assert.Equal(cancellation.Token, error.CancellationToken);
    }

    [Fact]
    public async Task Diagram_warning_reaches_the_snapshot_when_the_compiler_emits_no_topology()
    {
        const string warning = "Some diagram shapes could not be represented.";
        Mock<IArchitectureDiagramToGraphCompiler> compiler = new(MockBehavior.Strict);
        compiler.Setup(c => c.Compile(It.IsAny<ArchitectureDiagramModelRecord>(), It.IsAny<StructuredDiagramGraphCompileOptions>()))
            .Returns(new StructuredDiagramGraphCompileResult { Warnings = [warning] });
        KnowledgeGraphService service = new(
            new DefaultGraphBuilder(new GraphNodeFactory(), new DefaultGraphEdgeInferer(),
                new StructuredDiagramGraphMerger(compiler.Object)),
            new GraphValidator(), Options.Create(new KnowledgeGraphLimitsOptions()));
        ContextSnapshot input = new()
        {
            SnapshotId = Guid.NewGuid(),
            CanonicalObjects =
            [
                new CanonicalObject
                {
                    ObjectId = "shape", ObjectType = GraphNodeTypes.TopologyResource, Name = "Example",
                    SourceType = StructuredDiagramCanonicalSourceTypes.StructuredDiagram, SourceId = "diagram",
                    Properties = new Dictionary<string, string> { ["diagramNodeId"] = "shape" },
                },
            ],
        };

        GraphSnapshot result = await service.BuildSnapshotAsync(input, CancellationToken.None);

        Assert.Equal(warning, Assert.Single(result.Warnings));
        Assert.Equal(GraphNodeTypes.ContextSnapshot, Assert.Single(result.Nodes).NodeType);
        Assert.Empty(result.Edges);
    }

    [Fact]
    public async Task Truncation_keeps_edges_between_retained_nodes_using_validator_identity_rules()
    {
        GraphBuildResult build = new()
        {
            Nodes = [Node(" alpha "), Node("BETA"), Node("removed")],
            Edges = [Edge("ALPHA", " beta "), Edge("alpha", "removed")],
        };
        Mock<IGraphBuilder> builder = new(MockBehavior.Strict);
        builder.Setup(b => b.BuildAsync(It.IsAny<ContextSnapshot>(), It.IsAny<CancellationToken>())).ReturnsAsync(build);
        KnowledgeGraphService service = new(
            builder.Object, new GraphValidator(), Options.Create(new KnowledgeGraphLimitsOptions { MaxNodes = 2 }));

        GraphSnapshot result = await service.BuildSnapshotAsync(new ContextSnapshot(), CancellationToken.None);

        Assert.Equal(2, result.Nodes.Count);
        Assert.Same(build.Edges[0], Assert.Single(result.Edges));
        Assert.Contains("Graph truncated", Assert.Single(result.Warnings), StringComparison.Ordinal);
    }

    private static GraphNode Node(string id) =>
        new() { NodeId = id, Label = id, NodeType = GraphNodeTypes.TopologyResource };

    private static GraphEdge Edge(string from, string to) =>
        new() { FromNodeId = from, ToNodeId = to, EdgeType = GraphEdgeTypes.ConnectsTo };

    private sealed class Stage(Func<CancellationToken, Task> work) : IGraphMaterializationStage
    {
        public string Name => "last";
        public Task ApplyAsync(GraphMaterializationContext context, CancellationToken cancellationToken) =>
            work(cancellationToken);
    }
}

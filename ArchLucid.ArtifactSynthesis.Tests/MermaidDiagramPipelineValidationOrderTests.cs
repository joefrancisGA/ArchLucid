using ArchLucid.ArtifactSynthesis.Interfaces;
using ArchLucid.ArtifactSynthesis.Mermaid;
using ArchLucid.ArtifactSynthesis.Models;
using ArchLucid.Contracts.Persistence.Graph;

namespace ArchLucid.ArtifactSynthesis.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class MermaidDiagramPipelineValidationOrderTests
{
    [Theory]
    [InlineData("Not a flowchart", MermaidDiagramRenderStatus.Failed)]
    [InlineData("flowchart TD\n  a[A]", MermaidDiagramRenderStatus.Partitioned)]
    public async Task RenderAsync_validates_oversized_output_before_partitioning(
        string output,
        MermaidDiagramRenderStatus expected)
    {
        Fallbacks fallback = new();
        MermaidDiagramRenderPipeline pipeline = new(
            new ConstantRenderer(output),
            new MermaidDiagramComplexityAnalyzer(),
            new PassThroughRepairer(),
            new MermaidDiagramStructuralValidator(),
            new MermaidDiagramSemanticIntegrityGuard(),
            fallback);

        MermaidDiagramRenderResult result = await pipeline.RenderAsync(new MermaidDiagramRenderRequest
        {
            Ast = new DiagramAst { Title = "Oversized", Nodes = [new DiagramNode { NodeId = "a", Label = "A" }] },
            Thresholds = new MermaidDiagramReadabilityThresholds { MaxNodes = 0 },
            AllowAiRepair = true,
            AiRepairer = new UnexpectedAiRepairer(),
        }, new GraphSnapshot());

        Assert.Equal(expected, result.Status);
        MermaidDiagramRenderResult executive = MermaidDiagramExecutiveRenderCoercion.Coerce(DiagramMode.Executive, result);
        if (expected == MermaidDiagramRenderStatus.Failed)
        {
            Assert.Null(result.PrimaryMermaid);
            Assert.NotEmpty(result.ValidationErrors);
            Assert.Empty(result.FallbackArtifacts);
            Assert.Equal(0, fallback.CallCount);
            Assert.Equal(MermaidDiagramRenderStatus.Failed, executive.Status);
        }
        else
        {
            Assert.Equal(output, result.PrimaryMermaid);
            Assert.Empty(result.ValidationErrors);
            Assert.Single(result.FallbackArtifacts);
            Assert.NotNull(result.IndexMarkdown);
            Assert.Equal(1, fallback.CallCount);
            Assert.Equal(MermaidDiagramRenderStatus.Succeeded, executive.Status);
        }
    }

    [Theory]
    [InlineData(true, MermaidDiagramRenderStatus.Succeeded)]
    [InlineData(false, MermaidDiagramRenderStatus.Failed)]
    public async Task RenderAsync_keeps_the_integrity_check_for_under_budget_repairs(
        bool retainRequiredResource,
        MermaidDiagramRenderStatus expected)
    {
        Guid id = Guid.Parse("5b43a584-713b-4caf-af03-3c8cc4207d55");
        DiagramAst original = new()
        {
            Title = "Not a flowchart",
            Nodes = [new DiagramNode { NodeId = "a", Label = "A", CloudResourceId = id }],
        };
        DiagramAst proposed = new()
        {
            Title = "flowchart TD",
            Nodes = retainRequiredResource ? original.Nodes : [],
        };
        MermaidDiagramRenderPipeline pipeline = new(
            new TitleRenderer(),
            new MermaidDiagramComplexityAnalyzer(),
            new PassThroughRepairer(),
            new MermaidDiagramStructuralValidator(),
            new MermaidDiagramSemanticIntegrityGuard(),
            new Fallbacks());

        MermaidDiagramRenderResult result = await pipeline.RenderAsync(new MermaidDiagramRenderRequest
        {
            Ast = original,
            RequiredCloudResourceIds = [id],
            AllowAiRepair = true,
            AiRepairer = new FixedAiRepairer(proposed),
        });

        Assert.Equal(expected, result.Status);
        if (!retainRequiredResource)
        {
            Assert.Null(result.PrimaryMermaid);
            Assert.NotEmpty(result.ValidationErrors);
        }
    }

    private sealed class TitleRenderer : IDiagramRenderer
    {
        public string Format => "mermaid";
        public string Render(DiagramAst ast) => ast.Title;
    }

    private sealed class FixedAiRepairer(DiagramAst proposed) : IMermaidDiagramAiRepairer
    {
        public Task<DiagramAst?> TryRepairAsync(
            DiagramAst ast,
            IReadOnlyList<string> validationErrors,
            CancellationToken cancellationToken = default) => Task.FromResult<DiagramAst?>(proposed);
    }

    private sealed class ConstantRenderer(string output) : IDiagramRenderer
    {
        public string Format => "mermaid";
        public string Render(DiagramAst ast) => output;
    }

    private sealed class PassThroughRepairer : IMermaidDiagramDeterministicRepairer
    {
        public DiagramAst Repair(DiagramAst ast, out MermaidDiagramCollapseReport collapseReport)
        {
            collapseReport = new MermaidDiagramCollapseReport();
            return ast;
        }
    }

    private sealed class Fallbacks : IMermaidDiagramFallbackSetBuilder
    {
        public int CallCount { get; private set; }

        public IReadOnlyList<MermaidDiagramRenderArtifact> BuildFallbackSet(
            GraphSnapshot graph, MermaidDiagramReadabilityThresholds thresholds)
        {
            CallCount++;

            return
            [
                new MermaidDiagramRenderArtifact
                {
                    Key = "network",
                    Label = "Network",
                    Status = MermaidDiagramRenderStatus.Succeeded,
                },
            ];
        }

        public IReadOnlyList<MermaidDiagramRenderArtifact> BuildResourceGroupFallbackSet(
            GraphSnapshot graph, MermaidDiagramReadabilityThresholds thresholds) =>
            throw new InvalidOperationException("Expected general fallbacks.");
    }

    private sealed class UnexpectedAiRepairer : IMermaidDiagramAiRepairer
    {
        public Task<DiagramAst?> TryRepairAsync(
            DiagramAst ast,
            IReadOnlyList<string> validationErrors,
            CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("Oversized input must not be sent to the repairer.");
    }
}

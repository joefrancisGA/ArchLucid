using ArchLucid.ArtifactSynthesis.Compilers;
using ArchLucid.ArtifactSynthesis.Models;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.KnowledgeGraph;

using FluentAssertions;

namespace ArchLucid.ArtifactSynthesis.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class InventoryDiagramStaticSiteRelationshipApplierTests
{
    [Fact]
    public void Apply_labels_static_site_backend_edges()
    {
        DiagramAst ast = new()
        {
            Edges =
            [
                new DiagramEdge
                {
                    FromNodeId = "static-site",
                    ToNodeId = "api",
                    Label = GraphEdgeTypes.ConnectsTo,
                    InferenceSource = GraphEdgeInferenceSources.InventoryStaticSiteBackend,
                    ProvenanceKind = ProvenanceKind.ObservedFact.ToString(),
                },
            ],
        };

        InventoryDiagramStaticSiteRelationshipApplier.Apply(ast);

        DiagramEdge edge = ast.Edges.Should().ContainSingle().Subject;
        edge.Label.Should().Be("Static Web App backend is in configuration. An observed call was not stored.");
        edge.ProvenanceKind.Should().Be(ProvenanceKind.DerivedFact.ToString());
    }
}

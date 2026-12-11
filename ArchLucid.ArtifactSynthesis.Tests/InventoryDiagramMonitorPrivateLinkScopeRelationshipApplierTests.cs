using ArchLucid.ArtifactSynthesis.Compilers;
using ArchLucid.ArtifactSynthesis.Models;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.KnowledgeGraph;

using FluentAssertions;

namespace ArchLucid.ArtifactSynthesis.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class InventoryDiagramMonitorPrivateLinkScopeRelationshipApplierTests
{
    [Fact]
    public void Apply_labels_ampls_scoped_resource_edges()
    {
        DiagramAst ast = new()
        {
            Edges =
            [
                new DiagramEdge
                {
                    FromNodeId = "ampls",
                    ToNodeId = "appinsights",
                    Label = GraphEdgeTypes.ConnectsTo,
                    InferenceSource = GraphEdgeInferenceSources.InventoryAmplsScopedResource,
                    ProvenanceKind = ProvenanceKind.ObservedFact.ToString(),
                },
            ],
        };

        InventoryDiagramMonitorPrivateLinkScopeRelationshipApplier.Apply(ast);

        DiagramEdge edge = ast.Edges.Single();
        edge.Label.Should().Be(InventoryDiagramMonitorPrivateLinkScopeRelationshipApplier.Label);
        edge.ProvenanceKind.Should().Be(ProvenanceKind.DerivedFact.ToString());
        edge.FromNodeId.Should().Be("ampls");
        edge.ToNodeId.Should().Be("appinsights");
        edge.InferenceSource.Should().Be(GraphEdgeInferenceSources.InventoryAmplsScopedResource);
    }

    [Fact]
    public void Apply_leaves_non_ampls_scoped_resource_edges_unchanged()
    {
        DiagramAst ast = new()
        {
            Edges =
            [
                new DiagramEdge
                {
                    FromNodeId = "a",
                    ToNodeId = "b",
                    Label = GraphEdgeTypes.ConnectsTo,
                    InferenceSource = "inventory.discovery",
                    ProvenanceKind = ProvenanceKind.ObservedFact.ToString(),
                },
            ],
        };

        InventoryDiagramMonitorPrivateLinkScopeRelationshipApplier.Apply(ast);

        ast.Edges.Single().Label.Should().Be(GraphEdgeTypes.ConnectsTo);
        ast.Edges.Single().ProvenanceKind.Should().Be(ProvenanceKind.ObservedFact.ToString());
    }
}

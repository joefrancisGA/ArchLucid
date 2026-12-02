using ArchLucid.Contracts.Persistence.Context;
using ArchLucid.KnowledgeGraph.Inference;
using ArchLucid.KnowledgeGraph.Materialization;
using ArchLucid.KnowledgeGraph.Models;

namespace ArchLucid.KnowledgeGraph.Tests;

[Trait("Category", "Unit")]
public sealed class GraphEvidenceInferenceRegressionTests
{
    [Fact]
    public void Explicit_subnet_parent_wins_over_a_conflicting_network_label()
    {
        GraphNode east = Topology("east", "east-vnet", GraphTopologyCategories.Network);
        GraphNode west = Topology("west", "west-vnet", GraphTopologyCategories.Network);
        GraphNode subnet = Topology("sub", "east-vnet-subnet");
        subnet.Properties["parentNodeId"] = " WEST ";

        GraphEdge edge = Assert.Single(Infer(east, west, subnet),
            e => e.EdgeType == GraphEdgeTypes.ContainsResource && e.ToNodeId == "sub");
        Assert.Equal("west", edge.FromNodeId);
        Assert.Equal(GraphEdgeInferenceSources.ExplicitParentChild, edge.InferenceSource);
    }

    [Fact]
    public void Unresolved_explicit_parent_does_not_trigger_a_single_network_guess()
    {
        GraphNode network = Topology("net", "sample-vnet", GraphTopologyCategories.Network);
        GraphNode subnet = Topology("sub", "sample-subnet");
        subnet.Properties["parentNodeId"] = "not-in-snapshot";

        Assert.DoesNotContain(Infer(network, subnet),
            e => e.EdgeType == GraphEdgeTypes.ContainsResource && e.ToNodeId == "sub");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_network_node_cannot_be_its_own_parent(bool explicitParent)
    {
        GraphNode subnet = Topology("sub", "sample-subnet", GraphTopologyCategories.Network);
        if (explicitParent)
            subnet.Properties["parentNodeId"] = " SUB ";

        Assert.DoesNotContain(Infer(subnet), e => e.EdgeType == GraphEdgeTypes.ContainsResource);
    }

    [Theory]
    [InlineData(GraphNodeTypes.PolicyControl, CanonicalGraphPropertyKeys.ApplicableTopologyNodeIds, GraphEdgeTypes.AppliesTo)]
    [InlineData(GraphNodeTypes.Requirement, CanonicalGraphPropertyKeys.RelatedTopologyNodeIds, GraphEdgeTypes.RelatesTo)]
    [InlineData(GraphNodeTypes.SecurityBaseline, CanonicalGraphPropertyKeys.ProtectedTopologyNodeIds, GraphEdgeTypes.Protects)]
    public void Empty_explicit_scope_does_not_trigger_the_absent_scope_fallback(
        string objectType, string propertyKey, string edgeType)
    {
        GraphNode resource = Topology("res", "resource");
        GraphNode declaration = new() { NodeId = "decl", Label = "declaration", NodeType = objectType };
        Assert.Contains(Infer(resource, declaration), e => e.EdgeType == edgeType && e.ToNodeId == "res");

        declaration.Properties[propertyKey] = " , , ";
        Assert.DoesNotContain(Infer(resource, declaration), e => e.EdgeType == edgeType);

        declaration.Properties[propertyKey] = " RES ";
        Assert.Contains(Infer(resource, declaration), e => e.EdgeType == edgeType && e.ToNodeId == "res" && e.Weight == 1d);
    }

    [Fact]
    public void Resolve_prefers_an_exact_node_id_even_after_earlier_resource_and_label_aliases()
    {
        GraphNode labelAlias = Topology("alias", "declared");
        GraphNode resourceAlias = Topology("resource-alias", "example");
        resourceAlias.Properties["resourceId"] = "declared";
        GraphNode exact = Topology("DECLARED", "exact");

        Assert.Same(exact, DeclarationExistingNodeResolver.FindExistingDeclaredNode([labelAlias, resourceAlias, exact], "declared"));
        Assert.Same(exact, DeclarationExistingNodeResolver.FindExistingDeclaredNode([exact, resourceAlias, labelAlias], "declared"));
        Assert.Same(resourceAlias, DeclarationExistingNodeResolver.FindExistingDeclaredNode([labelAlias, resourceAlias], "declared"));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Resolve_rejects_ambiguous_aliases_but_retains_unique_matches(bool resourceIdentity)
    {
        GraphNode first = Topology("first", "shared");
        GraphNode second = Topology("second", "shared");
        GraphNode third = Topology("third", "unique");
        if (resourceIdentity)
        {
            first.Label = "one";
            second.Label = "two";
            first.Properties["resourceId"] = "shared";
            second.Properties["resourceId"] = "shared";
        }

        Assert.Null(DeclarationExistingNodeResolver.FindExistingDeclaredNode([first, second, third], "shared"));
        Assert.Null(DeclarationExistingNodeResolver.FindExistingDeclaredNode([second, first, third], "shared"));
        Assert.Same(third, DeclarationExistingNodeResolver.FindExistingDeclaredNode([first, second, third], "unique"));
    }

    private static GraphNode Topology(string id, string label, string? category = null) => new()
    {
        NodeId = id, Label = label, NodeType = GraphNodeTypes.TopologyResource, Category = category,
    };

    private static IReadOnlyList<GraphEdge> Infer(params GraphNode[] nodes) =>
        new DefaultGraphEdgeInferer().InferEdges(new ContextSnapshot { SnapshotId = Guid.NewGuid() }, nodes);
}

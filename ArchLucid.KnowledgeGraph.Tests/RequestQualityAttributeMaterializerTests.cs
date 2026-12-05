using ArchLucid.Contracts.Persistence.Graph;
using ArchLucid.KnowledgeGraph.Materialization;

using FluentAssertions;

namespace ArchLucid.KnowledgeGraph.Tests;

[Trait("Category", "Unit")]
public sealed class RequestQualityAttributeMaterializerTests
{
    [Fact]
    public void MaterializeFromQualityAttribute_parses_rto_into_availability_theme_node()
    {
        IReadOnlyList<GraphNode> nodes = RequestQualityAttributeMaterializer.MaterializeFromQualityAttribute(
            "RTO 4 hours for payment API",
            Guid.NewGuid());

        nodes.Should().ContainSingle();
        nodes[0].Properties["theme"].Should().Be("availability");
        nodes[0].Properties["rtoHours"].Should().Be("4");
    }

    [Fact]
    public void MaterializeFromQualityAttribute_parses_rpo_into_availability_theme_node()
    {
        IReadOnlyList<GraphNode> nodes = RequestQualityAttributeMaterializer.MaterializeFromQualityAttribute(
            "RPO 15 minutes for ledger database",
            Guid.NewGuid());

        nodes.Should().ContainSingle();
        nodes[0].Properties["theme"].Should().Be("availability");
        nodes[0].Properties["rpoHours"].Should().Be("0.25");
    }
    [Theory]
    [InlineData("RTO 5 months")]
    [InlineData("RPO 4 milestones")]
    [InlineData("Porto 4 hours")]
    public void MaterializeFromQualityAttribute_does_not_create_an_objective_from_partial_words(string brief)
    {
        RequestQualityAttributeMaterializer.MaterializeFromQualityAttribute(brief, Guid.NewGuid())
            .Should().BeEmpty();
    }

    [Fact]
    public void MaterializeFromQualityAttribute_keeps_a_valid_objective_alongside_an_unsupported_unit()
    {
        GraphNode node = Assert.Single(RequestQualityAttributeMaterializer.MaterializeFromQualityAttribute(
            "RTO 5 months, RPO 2h", Guid.NewGuid()));

        node.Properties.Should().NotContainKey("rtoHours");
        node.Properties["rpoHours"].Should().Be("2");
    }

}

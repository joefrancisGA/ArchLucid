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
    [Fact]
    public void An_unrepresentable_rto_in_days_does_not_hide_a_valid_rpo()
    {
        GraphNode node = Assert.Single(RequestQualityAttributeMaterializer.MaterializeFromQualityAttribute(
            FormattableString.Invariant($"RTO {decimal.MaxValue} days, RPO 2 hours"), Guid.NewGuid()));

        Assert.False(node.Properties.ContainsKey("rtoHours"));
        Assert.Equal("2", node.Properties["rpoHours"]);
    }

    [Fact]
    public void Day_conversion_skips_unrepresentable_values_and_uses_the_next_valid_objective()
    {
        GraphNode node = Assert.Single(RequestQualityAttributeMaterializer.MaterializeFromQualityAttribute(
            FormattableString.Invariant($"RTO {decimal.MaxValue} days, revised RTO 1.5 days"), Guid.NewGuid()));

        Assert.Equal("36.0", node.Properties["rtoHours"]);
    }
}

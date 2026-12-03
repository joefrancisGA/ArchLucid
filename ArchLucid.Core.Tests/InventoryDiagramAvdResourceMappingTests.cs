using ArchLucid.Core.AzureExtractor;

using FluentAssertions;

namespace ArchLucid.Core.Tests;

[Trait("Category", "Unit")]
public sealed class InventoryDiagramAvdResourceMappingTests
{
    [Fact]
    public void FormatHostPoolBoundaryLabel_uses_stored_host_pool_name_segment()
    {
        const string armId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.DesktopVirtualization/hostPools/pool-west";

        InventoryDiagramAvdResourceMapping.FormatHostPoolBoundaryLabel(armId).Should().Be("pool-west");
    }

    [Fact]
    public void FormatOmittedAvdSummaryBoundaryLabel_pluralizes_host_pools_and_session_hosts()
    {
        InventoryDiagramAvdResourceMapping.FormatOmittedAvdSummaryBoundaryLabel(2, 3).Should()
            .Be("2 host pools and 3 session hosts omitted from this diagram.");
    }

    [Theory]
    [InlineData(1, 3, "1 host pool and 3 session hosts omitted from this diagram.")]
    [InlineData(2, 1, "2 host pools and 1 session host omitted from this diagram.")]
    [InlineData(1, 1, "1 host pool and 1 session host omitted from this diagram.")]
    public void FormatOmittedAvdSummaryBoundaryLabel_inflects_each_count_independently(
        int hostPoolCount, int sessionHostCount, string expected)
    {
        InventoryDiagramAvdResourceMapping.FormatOmittedAvdSummaryBoundaryLabel(hostPoolCount, sessionHostCount)
            .Should().Be(expected);
    }
}

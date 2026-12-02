using ArchLucid.Core.AzureExtractor;

using FluentAssertions;

namespace ArchLucid.Core.Tests.AzureExtractor;

[Trait("Category", "Unit")]
public sealed class InventoryDiagramSharedServiceCatalogTests
{
    [Theory]
    [InlineData("Microsoft.Insights/actionGroups")]
    [InlineData("  microsoft.insights/ACTIONGROUPS  ")]
    public void IsSharedService_accepts_catalog_entries_with_arm_case_and_spacing_variations(string resourceType)
    {
        InventoryDiagramSharedServiceCatalog.IsSharedService(resourceType).Should().BeTrue();
    }

    [Fact]
    public void IsSharedService_returns_true_only_for_catalog_types()
    {
        InventoryDiagramSharedServiceCatalog.IsSharedService("Microsoft.OperationalInsights/workspaces")
            .Should().BeTrue();
        InventoryDiagramSharedServiceCatalog.IsSharedService("Microsoft.KeyVault/vaults")
            .Should().BeFalse();
        InventoryDiagramSharedServiceCatalog.IsSharedService("Microsoft.RecoveryServices/vaults")
            .Should().BeFalse();
        InventoryDiagramSharedServiceCatalog.IsSharedService("Microsoft.Storage/storageAccounts")
            .Should().BeFalse();
    }
}

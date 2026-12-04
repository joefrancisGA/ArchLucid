using ArchLucid.Core.Costing;

namespace ArchLucid.Core.Tests.Costing;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class AzureRetailPricesStandardSkuMatchingTests
{
    [Theory]
    [InlineData("Standard_E2s_v5")]
    [InlineData("STANDARD_E2S_V5")]
    [InlineData("standard_e2s_v5")]
    [InlineData(" Standard  E2s v5 ")]
    public void Matches_unqualified_name_at_the_standard_tier_boundary(string retailSku)
    {
        Assert.True(AzureRetailPricesCatalogClient.RowMatchesSku("E2s_v5", retailSku));
    }

    [Theory]
    [InlineData("Standard_VE2s_v5")]
    [InlineData("STANDARD_VE2S_V5")]
    [InlineData("standard_ve2s_v5")]
    [InlineData("Standard_vE2s_v5")]
    public void Does_not_treat_an_embedded_family_as_its_own_sku(string retailSku)
    {
        Assert.False(AzureRetailPricesCatalogClient.RowMatchesSku("E2s_v5", retailSku));
    }

    [Theory]
    [InlineData("Standard_D4", "Standard_D48s_v5", false)]
    [InlineData("Standard_D4", "Standard_D4s_v5", false)]
    [InlineData("Standard_D4s_v5", "STANDARD_D4S_V5", true)]
    [InlineData("Standard_E2s_v5", "", false)]
    public void Preserves_exact_matches_and_existing_suffix_boundaries(
        string armSku,
        string retailSku,
        bool expected)
    {
        Assert.Equal(expected, AzureRetailPricesCatalogClient.RowMatchesSku(armSku, retailSku));
    }
}

using ArchLucid.Core.Costing;

using FluentAssertions;

namespace ArchLucid.Core.Tests.Costing;

[Trait("Category", "Unit")]
public sealed class AzureRetailPricesSkuMatchersCompactWekksTests
{
    [Theory]
    [InlineData("10wekks")]
    public void LooksLikeConsumptionUsd_accepts_compactwekks_week_unit_of_measure_synonyms(string unitOfMeasure)
    {
        AzureRetailPricesCatalogClient.RetailPriceDto dto = new()
        {
            CurrencyCode = "USD",
            Type = "Consumption",
            UnitOfMeasure = unitOfMeasure,
            UnitPrice = 1m,
        };

        AzureRetailPricesCatalogClient.LooksLikeConsumptionUsd(dto).Should().BeTrue();
    }

    [Theory]
    [InlineData("1wk")]
    [InlineData("1wel")]
    [InlineData("1wek")]
    [InlineData("1wks")]
    [InlineData("1wekks")]
    [InlineData("1weks")]
    [InlineData("1weel")]
    [InlineData("1wels")]
    [InlineData("1weels")]
    [InlineData("1weekes")]
    public void Single_digit_week_aliases_are_classified_and_converted(string unitOfMeasure)
    {
        AzureRetailPricesCatalogClient.RetailPriceDto dto = new()
        {
            CurrencyCode = "USD",
            Type = "Consumption",
            UnitOfMeasure = unitOfMeasure,
            UnitPrice = 2m,
        };

        AzureRetailPricesCatalogClient.LooksLikeConsumptionUsd(dto).Should().BeTrue();
        AzureRetailPricesCatalogClient.TryMonthlyUsdFromRow(dto, 3, out decimal monthly).Should().BeTrue();
        monthly.Should().Be(2m * (decimal)AzureRetailPricesCatalogClient.WeeksPerMonthAssumption * 3);
    }
}

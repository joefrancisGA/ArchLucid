using System.Globalization;

using ArchLucid.Contracts.User;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests;

[Trait("Category", "Unit")]
public sealed class RoiLoadedHourlyCostUsdValuesTests
{
    [Fact]
    public void Stored_fractional_cost_round_trips_under_a_comma_decimal_culture()
    {
        CultureInfo original = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
            string stored = RoiLoadedHourlyCostUsdValues.Serialize(20.25m);

            stored.Should().Be("20.25");
            RoiLoadedHourlyCostUsdValues.ParseOrDefault(stored).Should().Be(20.25m);
            RoiLoadedHourlyCostUsdValues.IsExplicitValue(stored).Should().BeTrue();
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }

    [Theory]
    [InlineData("20,25")]
    [InlineData("1,000.25")]
    [InlineData("0.99")]
    [InlineData("10000.01")]
    [InlineData(null)]
    public void Invalid_or_out_of_range_storage_is_not_explicit(string? stored)
    {
        CultureInfo original = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");

            RoiLoadedHourlyCostUsdValues.ParseOrDefault(stored).Should().Be(RoiLoadedHourlyCostUsdValues.Default);
            RoiLoadedHourlyCostUsdValues.IsExplicitValue(stored).Should().BeFalse();
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }

    [Fact]
    public void Threshold_amounts_are_explicit()
    {
        RoiLoadedHourlyCostUsdValues.ParseOrDefault("1").Should().Be(1m);
        RoiLoadedHourlyCostUsdValues.ParseOrDefault("10000").Should().Be(10000m);
        RoiLoadedHourlyCostUsdValues.IsExplicitValue("1").Should().BeTrue();
        RoiLoadedHourlyCostUsdValues.IsExplicitValue("10000").Should().BeTrue();
    }

    [Fact]
    public void Serialize_rounds_half_cent_up_before_storage()
    {
        string stored = RoiLoadedHourlyCostUsdValues.Serialize(20.245m);

        stored.Should().Be("20.25");
        RoiLoadedHourlyCostUsdValues.ParseOrDefault(stored).Should().Be(20.25m);
    }
}

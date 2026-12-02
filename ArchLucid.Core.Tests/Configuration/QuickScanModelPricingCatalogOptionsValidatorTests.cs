using ArchLucid.Core.Configuration;

using Microsoft.Extensions.Options;

namespace ArchLucid.Core.Tests.Configuration;

[Trait("Suite", "Configuration")]
public sealed class QuickScanModelPricingCatalogOptionsValidatorTests
{
    private readonly QuickScanModelPricingCatalogOptionsValidator _sut = new();

    [Fact]
    public void Validate_returns_a_configuration_failure_for_missing_entries()
    {
        QuickScanModelPricingCatalogOptions options = new() { Entries = null! };

        ValidateOptionsResult result = _sut.Validate(Options.DefaultName, options);

        Assert.True(result.Failed);
        Assert.Contains(nameof(options.Entries), Assert.Single(result.Failures));
    }

    [Fact]
    public void Validate_identifies_an_empty_row_and_checks_remaining_entries()
    {
        QuickScanModelPricingCatalogOptions options = new()
        {
            Entries =
            [
                null!,
                new QuickScanModelPricingCatalogEntry
                {
                    ModelId = "model-a",
                    InputUsdPerMillionTokens = -1m,
                },
            ],
        };

        ValidateOptionsResult result = _sut.Validate(Options.DefaultName, options);

        Assert.True(result.Failed);
        Assert.Collection(result.Failures,
            error => Assert.Contains("Entries[0]", error),
            error => Assert.Contains("model-a", error));
    }

    [Fact]
    public void Validate_rejects_zero_pricing_age_even_for_an_empty_catalog()
    {
        QuickScanModelPricingCatalogOptions options = new() { MaxPricingAgeDays = 0 };

        ValidateOptionsResult result = _sut.Validate(Options.DefaultName, options);

        Assert.True(result.Failed);
        Assert.Contains(nameof(options.MaxPricingAgeDays), Assert.Single(result.Failures));
    }

    [Theory]
    [InlineData(-1, 128_000, 4_096, "pricing rates")]
    [InlineData(0, 0, 4_096, "token limits")]
    [InlineData(0, 128_000, 0, "token limits")]
    public void Validate_rejects_invalid_output_rates_and_token_dimensions(
        int outputPrice, int contextTokens, int outputTokens, string expectedError)
    {
        QuickScanModelPricingCatalogOptions options = new()
        {
            Entries =
            [
                new QuickScanModelPricingCatalogEntry
                {
                    ModelId = "model-b",
                    OutputUsdPerMillionTokens = outputPrice,
                    MaxContextTokens = contextTokens,
                    MaxOutputTokens = outputTokens,
                },
            ],
        };

        ValidateOptionsResult result = _sut.Validate(Options.DefaultName, options);

        Assert.True(result.Failed);
        string failure = Assert.Single(result.Failures);
        Assert.Contains("model-b", failure);
        Assert.Contains(expectedError, failure);
    }

    [Fact]
    public void Validate_accepts_an_empty_catalog_and_a_valid_entry()
    {
        QuickScanModelPricingCatalogOptions options = new();

        Assert.True(_sut.Validate(Options.DefaultName, options).Succeeded);

        options.Entries.Add(new QuickScanModelPricingCatalogEntry { ModelId = "model-a" });

        Assert.True(_sut.Validate(Options.DefaultName, options).Succeeded);
    }
}

using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.InfraEvidence;

[Trait("Category", "Unit")]
public sealed class TenantBrandingPresentationResponseDeserializationTests
{
    private static readonly Guid LogoAssetId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    private const string PopulatedJson = """
        {
          "context": "masthead",
          "mastheadDisplayName": "Northwind",
          "usesTenantVisualBrand": true,
          "showPoweredByArchLucid": false,
          "showArchLucidMarkInMasthead": true,
          "isProductBrand": false,
          "colors": {
            "primary": "#112233",
            "accent": "#445566"
          },
          "logoAssetId": "11111111-1111-1111-1111-111111111111",
          "logoHttpsUrl": "https://cdn.example/logo.svg",
          "logoContentPath": "/brand/logo.svg"
        }
        """;

    [Fact]
    public void Deserialize_null_colors_yields_non_null_colors_not_null()
    {
        const string json = """
            {
              "context": "masthead",
              "colors": null
            }
            """;

        TenantBrandingPresentationResponse? response =
            JsonSerializer.Deserialize<TenantBrandingPresentationResponse>(json, ContractJson.Default);

        response.Should().NotBeNull();
        response!.Context.Should().Be("masthead");
        // The setter replaces a JSON null with a new color object.
        response.Colors.Should().NotBeNull();
        response.Colors.Primary.Should().BeNull();
        response.Colors.Accent.Should().BeNull();
    }

    [Fact]
    public void Deserialize_omitted_payload_keeps_empty_brand_defaults()
    {
        const string json = "{}";

        TenantBrandingPresentationResponse? response =
            JsonSerializer.Deserialize<TenantBrandingPresentationResponse>(json, ContractJson.Default);

        response.Should().NotBeNull();
        // Omitted properties never call setters, so field initializers remain.
        response!.Context.Should().BeEmpty();
        response.MastheadDisplayName.Should().BeEmpty();
        response.UsesTenantVisualBrand.Should().BeFalse();
        response.ShowPoweredByArchLucid.Should().BeFalse();
        response.ShowArchLucidMarkInMasthead.Should().BeFalse();
        response.IsProductBrand.Should().BeFalse();
        response.Colors.Should().NotBeNull();
        response.Colors.Primary.Should().BeNull();
        response.LogoAssetId.Should().BeNull();
        response.LogoHttpsUrl.Should().BeNull();
        response.LogoContentPath.Should().BeNull();
    }

    [Fact]
    public void Deserialize_preserves_masthead_colors_and_logo()
    {
        TenantBrandingPresentationResponse? response =
            JsonSerializer.Deserialize<TenantBrandingPresentationResponse>(PopulatedJson, ContractJson.Default);

        response.Should().NotBeNull();
        AssertPopulatedPresentation(response!);
    }

    [Fact]
    public void Deserialize_round_trips_branding_presentation()
    {
        TenantBrandingPresentationResponse? response =
            JsonSerializer.Deserialize<TenantBrandingPresentationResponse>(PopulatedJson, ContractJson.Default);

        response.Should().NotBeNull();
        string roundTrip = JsonSerializer.Serialize(response, ContractJson.Default);
        TenantBrandingPresentationResponse? restored =
            JsonSerializer.Deserialize<TenantBrandingPresentationResponse>(roundTrip, ContractJson.Default);

        restored.Should().NotBeNull();
        AssertPopulatedPresentation(restored!);
    }

    private static void AssertPopulatedPresentation(TenantBrandingPresentationResponse response)
    {
        response.Context.Should().Be("masthead");
        response.MastheadDisplayName.Should().Be("Northwind");
        response.UsesTenantVisualBrand.Should().BeTrue();
        response.ShowPoweredByArchLucid.Should().BeFalse();
        response.ShowArchLucidMarkInMasthead.Should().BeTrue();
        response.IsProductBrand.Should().BeFalse();
        response.Colors.Primary.Should().Be("#112233");
        response.Colors.Accent.Should().Be("#445566");
        // Omitted color slots stay null, and Default omits them on serialize.
        response.Colors.Secondary.Should().BeNull();
        response.Colors.Background.Should().BeNull();
        response.Colors.Foreground.Should().BeNull();
        response.LogoAssetId.Should().Be(LogoAssetId);
        response.LogoHttpsUrl.Should().Be("https://cdn.example/logo.svg");
        response.LogoContentPath.Should().Be("/brand/logo.svg");
    }
}

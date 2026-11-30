using ArchLucid.Cli.Commands;

namespace ArchLucid.Cli.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class MarketplacePricingPayloadTests
{
    [Theory]
    [InlineData("[]", false)]
    [InlineData("null", false)]
    [InlineData("{", false)]
    [InlineData("{\"teamStripeCheckoutUrl\":42}", false)]
    [InlineData("{}", true)]
    [InlineData("{\"teamStripeCheckoutUrl\":null}", true)]
    public void Evaluate_distinguishes_invalid_pricing_from_an_optional_missing_checkout_url(string pricing, bool expectedPass)
    {
        DirectoryInfo root = Directory.CreateTempSubdirectory();
        try
        {
            string api = Directory.CreateDirectory(Path.Combine(root.FullName, "ArchLucid.Api")).FullName;
            File.WriteAllText(Path.Combine(api, "appsettings.json"), """{"Billing":{"AzureMarketplace":{"MarketplaceOfferId":"example"}}}""");
            string ui = Directory.CreateDirectory(Path.Combine(root.FullName, "archlucid-ui", "public")).FullName;
            File.WriteAllText(Path.Combine(ui, "pricing.json"), pricing);

            IReadOnlyList<MarketplacePreflightStepResult> steps = MarketplacePreflightRunner.Evaluate(root.FullName);
            MarketplacePreflightStepResult checkout = Assert.Single(steps, step => step.Id == "team_stripe_checkout_url");

            Assert.Equal(expectedPass, checkout.Passed);
            Assert.Contains(steps, step => step.Id == "marketplace_go_live" && step.NotAutomated);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }
}

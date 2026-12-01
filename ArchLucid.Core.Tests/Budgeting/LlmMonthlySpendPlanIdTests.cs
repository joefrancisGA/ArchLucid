using ArchLucid.Core.Billing;
using ArchLucid.Core.Budgeting;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.Tenancy;

using FluentAssertions;

namespace ArchLucid.Core.Tests.Budgeting;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class LlmMonthlySpendPlanIdTests
{
    [Fact]
    public void FromCommercialPackaging_maps_one_seat_subscription_to_architect()
    {
        BillingSubscriptionSnapshot subscription = new("stripe", nameof(TenantTier.Standard), 1, 1, "Active");

        string? planId = LlmMonthlySpendPlanId.FromCommercialPackaging(
            CommercialPackagingTierLabels.Team,
            subscription);

        planId.Should().Be(LlmMonthlySpendPlanId.Architect);
    }

    [Theory]
    [InlineData(BillingProviderNames.AzureMarketplace, "team", 75)]
    [InlineData(BillingProviderNames.Noop, "team", 75)]
    [InlineData("sTrIpE", "architect", 35)]
    public void FromCommercialPackaging_one_seat_team_only_uses_architect_cap_for_stripe(
        string billingProvider,
        string expectedPlanId,
        int expectedHardCutoff)
    {
        BillingSubscriptionSnapshot subscription = new(
            billingProvider, nameof(TenantTier.Standard), 1, 1, "Active");
        LlmMonthlyTenantDollarBudgetOptions options = new()
        {
            HardCutoffUsdPerUtcMonth = 100m,
            ByPlan =
            {
                ["architect"] = new LlmMonthlyTenantPlanBudgetOptions { HardCutoffUsdPerUtcMonth = 35m },
                ["team"] = new LlmMonthlyTenantPlanBudgetOptions { HardCutoffUsdPerUtcMonth = 75m },
            },
        };

        string? planId = LlmMonthlySpendPlanId.FromCommercialPackaging(
            CommercialPackagingTierLabels.Team,
            subscription);

        Assert.Equal(expectedPlanId, planId);
        Assert.Equal((decimal)expectedHardCutoff, options.ResolveHardCutoffUsdPerUtcMonth(planId));
    }

    [Fact]
    public void FromCommercialPackaging_maps_team_label_when_subscription_reports_zero_seats()
    {
        BillingSubscriptionSnapshot subscription = new("stripe", nameof(TenantTier.Standard), 0, 1, "Active");

        string? planId = LlmMonthlySpendPlanId.FromCommercialPackaging(
            CommercialPackagingTierLabels.Team,
            subscription);

        planId.Should().Be(LlmMonthlySpendPlanId.Team);
    }

    [Fact]
    public void FromCommercialPackaging_maps_team_label_when_subscription_is_the_five_seat_bundle()
    {
        BillingSubscriptionSnapshot subscription = new("stripe", nameof(TenantTier.Standard), 5, 1, "Active");

        string? planId = LlmMonthlySpendPlanId.FromCommercialPackaging(
            CommercialPackagingTierLabels.Team,
            subscription);

        planId.Should().Be(LlmMonthlySpendPlanId.Team);
    }

    [Fact]
    public void FromCommercialPackaging_maps_professional_label()
    {
        string? planId = LlmMonthlySpendPlanId.FromCommercialPackaging(
            CommercialPackagingTierLabels.Professional,
            subscription: null);

        planId.Should().Be(LlmMonthlySpendPlanId.Professional);
    }

    [Fact]
    public void FromCommercialPackaging_maps_professional_label_before_one_seat_architect_shortcut()
    {
        BillingSubscriptionSnapshot subscription = new("stripe", nameof(TenantTier.Standard), 1, 1, "Active");

        string? planId = LlmMonthlySpendPlanId.FromCommercialPackaging(
            CommercialPackagingTierLabels.Professional,
            subscription);

        planId.Should().Be(LlmMonthlySpendPlanId.Professional);
    }

    [Fact]
    public void FromCommercialPackaging_returns_null_for_enterprise_with_one_seat_subscription()
    {
        BillingSubscriptionSnapshot subscription = new("stripe", nameof(TenantTier.Enterprise), 1, 1, "Active");

        string? planId = LlmMonthlySpendPlanId.FromCommercialPackaging(
            CommercialPackagingTierLabels.Enterprise,
            subscription);

        planId.Should().BeNull(
            "Enterprise packaging has no Stripe LLM SKU; the Architect shortcut must not apply");
    }

    [Fact]
    public void FromCommercialPackaging_does_not_use_architect_for_one_seat_with_two_workspaces()
    {
        BillingSubscriptionSnapshot subscription = new("stripe", nameof(TenantTier.Standard), 1, 2, "Active");

        string? planId = LlmMonthlySpendPlanId.FromCommercialPackaging(
            CommercialPackagingTierLabels.Team,
            subscription);

        planId.Should().Be(LlmMonthlySpendPlanId.Team);
    }

    [Fact]
    public void FromCommercialPackaging_returns_null_for_enterprise_and_unknown()
    {
        LlmMonthlySpendPlanId.FromCommercialPackaging(CommercialPackagingTierLabels.Enterprise, null)
            .Should()
            .BeNull();
        LlmMonthlySpendPlanId.FromCommercialPackaging(null, null).Should().BeNull();
    }
}

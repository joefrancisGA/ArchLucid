using ArchLucid.Core.Billing;
using ArchLucid.Core.Configuration;

namespace ArchLucid.Core.Budgeting;

/// <summary>
///     Keys for <c>LlmMonthlyTenantDollarBudget:ByPlan</c>. Distinct from marketplace tier labels because Architect is a
///     Stripe SKU, not a <see cref="CommercialPackagingTierLabels" /> value.
/// </summary>
public static class LlmMonthlySpendPlanId
{
    public const string Architect = "architect";

    public const string Team = "team";

    public const string Professional = "professional";

    /// <summary>
    ///     Stripe Team bills the 5-seat bundle, so a 1-seat / 1-workspace Stripe subscription is the Architect SKU.
    ///     Marketplace Team can also have one seat and must keep its Team budget.
    /// </summary>
    public static string? FromCommercialPackaging(
        string? commercialTierLabel,
        BillingSubscriptionSnapshot? subscription)
    {
        if (string.Equals(commercialTierLabel, CommercialPackagingTierLabels.Enterprise, StringComparison.Ordinal))
        {
            return null;
        }

        if (string.Equals(commercialTierLabel, CommercialPackagingTierLabels.Team, StringComparison.Ordinal)
            && subscription is not null
            && string.Equals(subscription.Provider, BillingProviderNames.Stripe, StringComparison.OrdinalIgnoreCase)
            && subscription.SeatsPurchased == 1
            && subscription.WorkspacesPurchased <= CommercialPackagingLimits.TeamWorkspacesIncluded)
        {
            return Architect;
        }

        if (string.Equals(commercialTierLabel, CommercialPackagingTierLabels.Team, StringComparison.Ordinal))
        {
            return Team;
        }

        if (string.Equals(
                commercialTierLabel,
                CommercialPackagingTierLabels.Professional,
                StringComparison.Ordinal))
        {
            return Professional;
        }

        return null;
    }
}

using ArchLucid.Core.Budgeting;

namespace ArchLucid.Application.Budgeting.Wallet;

public interface ILlmTenantWalletRefillStage
{
    Task<bool> TryAutoRefillAsync(Guid tenantId, Guid correlationId, CancellationToken cancellationToken = default);

    /// <summary>Credits a verified successful payment or retries an already-confirmed credit.</summary>
    Task<LlmTenantWalletCreditResult> CreditConfirmedPaymentAsync(
        Guid tenantId,
        decimal amountUsd,
        Guid correlationId,
        string paymentIntentId,
        CancellationToken cancellationToken = default);

    /// <summary>
    ///     Auto-refill count for the current UTC month; prior-month rows display as zero until the next refill writes.
    /// </summary>
    int VisibleAutoRefillsThisUtcMonth(LlmTenantWalletStateReadModel state);

    Task EnqueueAutoRefillIfBalanceBelowTriggerAsync(
        Guid tenantId,
        Guid correlationId,
        CancellationToken cancellationToken = default);
}

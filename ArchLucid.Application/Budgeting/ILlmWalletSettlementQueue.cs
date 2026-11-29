namespace ArchLucid.Application.Budgeting;

/// <summary>Post-completion wallet debits and auto-refill triggers (TB-014).</summary>
public interface ILlmWalletSettlementQueue
{
    void EnqueueConsume(Guid tenantId, decimal amountUsd, Guid correlationId, decimal authorizedUsd = 0m);

    void EnqueueAutoRefill(Guid tenantId, Guid correlationId);

    /// <summary>Retry a repository credit after the provider confirmed payment. Never enqueue pending payment here.</summary>
    void EnqueueConfirmedRefillCredit(Guid tenantId, decimal amountUsd, Guid correlationId, string stripePaymentIntentId);
}

namespace ArchLucid.Core.Billing;

public enum StripeWalletRefillPaymentStatus
{
    Unverified,
    Pending,
    Succeeded,
    Failed,
}

/// <summary>Provider-verified state of an existing tenant-owned USD wallet refill.</summary>
public readonly record struct StripeWalletRefillPayment(
    StripeWalletRefillPaymentStatus Status,
    decimal AmountReceivedUsd = 0m);

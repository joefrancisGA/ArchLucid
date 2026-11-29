using System.Globalization;

using ArchLucid.Core.Billing;
using ArchLucid.Core.Configuration;

using Microsoft.Extensions.Options;

using Stripe;

namespace ArchLucid.Persistence.Billing.Stripe;

public sealed class StripeWalletGateway(IOptionsMonitor<BillingOptions> billingOptions) : IStripeWalletGateway
{
    internal const string RefillPurpose = "llm_wallet_refill";

    private readonly IOptionsMonitor<BillingOptions> _billingOptions =
        billingOptions ?? throw new ArgumentNullException(nameof(billingOptions));

    public async Task<StripeWalletChargeResult> ChargeRefillAsync(
        Guid tenantId,
        string stripeCustomerId,
        string stripePaymentMethodId,
        decimal amountUsd,
        Guid correlationId,
        CancellationToken cancellationToken = default)
    {
        string? secretKey = _billingOptions.CurrentValue.Stripe.SecretKey?.Trim();

        if (string.IsNullOrWhiteSpace(secretKey))
            return StripeWalletChargeResult.Failed(null, "Billing:Stripe:SecretKey is not configured.");

        long amountCents = (long)decimal.Round(amountUsd * 100m, 0, MidpointRounding.AwayFromZero);

        if (amountCents < 50)
            return StripeWalletChargeResult.Failed(null, "Refill amount below Stripe minimum.");

        PaymentIntentCreateOptions options = new()
        {
            Amount = amountCents,
            Currency = "usd",
            Customer = stripeCustomerId,
            PaymentMethod = stripePaymentMethodId,
            Confirm = true,
            OffSession = true,
            Metadata = new Dictionary<string, string>
            {
                ["tenant_id"] = tenantId.ToString("D", CultureInfo.InvariantCulture),
                ["purpose"] = RefillPurpose,
                ["correlation_id"] = correlationId.ToString("D", CultureInfo.InvariantCulture),
            },
        };

        RequestOptions requestOptions = new() { ApiKey = secretKey };

        try
        {
            PaymentIntentService service = new();
            PaymentIntent intent = await service.CreateAsync(options, requestOptions, cancellationToken).ConfigureAwait(false);

            if (string.Equals(intent.Status, "succeeded", StringComparison.OrdinalIgnoreCase))
                return StripeWalletChargeResult.Ok(intent.Id);

            if (string.Equals(intent.Status, "processing", StringComparison.OrdinalIgnoreCase)
                || string.Equals(intent.Status, "requires_capture", StringComparison.OrdinalIgnoreCase))
            {
                return StripeWalletChargeResult.AwaitingCompletion(intent.Id, intent.Status);
            }

            return StripeWalletChargeResult.Failed(intent.LastPaymentError?.DeclineCode, intent.LastPaymentError?.Message ?? intent.Status);
        }
        catch (StripeException ex)
        {
            return StripeWalletChargeResult.Failed(ex.StripeError?.DeclineCode, ex.Message);
        }
    }

    public async Task<StripeWalletRefillPayment> GetRefillPaymentAsync(
        Guid tenantId,
        string paymentIntentId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        string? secretKey = _billingOptions.CurrentValue.Stripe.SecretKey?.Trim();

        if (tenantId == Guid.Empty || string.IsNullOrWhiteSpace(paymentIntentId) || string.IsNullOrWhiteSpace(secretKey))
            return default;

        try
        {
            PaymentIntent intent = await new PaymentIntentService()
                .GetAsync(paymentIntentId, requestOptions: new RequestOptions { ApiKey = secretKey }, cancellationToken: cancellationToken)
                .ConfigureAwait(false);

            return ClassifyRefillPayment(intent, tenantId, paymentIntentId);
        }
        catch (StripeException)
        {
            // A failed read is not proof that the payment failed or succeeded.
            return default;
        }
    }

    internal static StripeWalletRefillPayment ClassifyRefillPayment(PaymentIntent intent, Guid tenantId, string paymentIntentId)
    {
        if (tenantId == Guid.Empty
            || !string.Equals(intent.Id, paymentIntentId, StringComparison.Ordinal)
            || !string.Equals(intent.Currency, "usd", StringComparison.OrdinalIgnoreCase)
            || intent.Metadata is null
            || !intent.Metadata.TryGetValue("purpose", out string? purpose)
            || !string.Equals(purpose, RefillPurpose, StringComparison.Ordinal)
            || !intent.Metadata.TryGetValue("tenant_id", out string? tenant)
            || !Guid.TryParse(tenant, out Guid intentTenantId)
            || intentTenantId != tenantId)
        {
            return default;
        }

        return intent.Status switch
        {
            "succeeded" when intent.AmountReceived > 0 =>
                new(StripeWalletRefillPaymentStatus.Succeeded, intent.AmountReceived / 100m),
            "succeeded" => default,
            "canceled" or "requires_payment_method" => new(StripeWalletRefillPaymentStatus.Failed),
            _ => new(StripeWalletRefillPaymentStatus.Pending),
        };
    }
}

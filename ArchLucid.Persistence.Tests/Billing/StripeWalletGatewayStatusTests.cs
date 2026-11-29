using ArchLucid.Core.Billing;
using ArchLucid.Persistence.Billing.Stripe;

using Stripe;

namespace ArchLucid.Persistence.Tests.Billing;

[Trait("Category", "Unit")]
[Trait("Suite", "Persistence")]
public sealed class StripeWalletGatewayStatusTests
{
    private static readonly Guid TenantId = Guid.Parse("e4e8172e-4d22-4da9-8790-8049bfd319a4");
    private const string PaymentId = "pi_status_test";

    [Theory]
    [InlineData("processing", StripeWalletRefillPaymentStatus.Pending)]
    [InlineData("requires_capture", StripeWalletRefillPaymentStatus.Pending)]
    [InlineData("canceled", StripeWalletRefillPaymentStatus.Failed)]
    [InlineData("requires_payment_method", StripeWalletRefillPaymentStatus.Failed)]
    public void Non_success_states_never_expose_funds(string status, StripeWalletRefillPaymentStatus expected)
    {
        StripeWalletRefillPayment result = StripeWalletGateway.ClassifyRefillPayment(Intent(status), TenantId, PaymentId);

        Assert.Equal(expected, result.Status);
        Assert.Equal(0m, result.AmountReceivedUsd);
    }

    [Fact]
    public void Confirmed_payment_uses_amount_received_not_amount_requested()
    {
        StripeWalletRefillPayment result = StripeWalletGateway.ClassifyRefillPayment(Intent("succeeded"), TenantId, PaymentId);

        Assert.Equal(new StripeWalletRefillPayment(StripeWalletRefillPaymentStatus.Succeeded, 25.42m), result);
    }

    [Fact]
    public void Missing_funds_or_mismatched_ownership_never_confirm_payment()
    {
        PaymentIntent intent = Intent("succeeded");
        Assert.Equal(default, StripeWalletGateway.ClassifyRefillPayment(intent, Guid.NewGuid(), PaymentId));
        Assert.Equal(default, StripeWalletGateway.ClassifyRefillPayment(intent, TenantId, "pi_other"));
        intent.Currency = "eur";
        Assert.Equal(default, StripeWalletGateway.ClassifyRefillPayment(intent, TenantId, PaymentId));
        intent.Currency = "usd";
        intent.Metadata["purpose"] = "not-a-refill";
        Assert.Equal(default, StripeWalletGateway.ClassifyRefillPayment(intent, TenantId, PaymentId));
        intent.Metadata["purpose"] = StripeWalletGateway.RefillPurpose;
        intent.AmountReceived = 0;
        Assert.Equal(default, StripeWalletGateway.ClassifyRefillPayment(intent, TenantId, PaymentId));
    }

    private static PaymentIntent Intent(string status) => new()
    {
        Id = PaymentId,
        Status = status,
        Currency = "usd",
        Amount = 5000,
        AmountReceived = 2542,
        Metadata = new Dictionary<string, string>
        {
            ["tenant_id"] = TenantId.ToString("D"),
            ["purpose"] = StripeWalletGateway.RefillPurpose,
        },
    };
}

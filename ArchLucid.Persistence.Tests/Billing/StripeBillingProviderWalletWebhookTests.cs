using System.Security.Cryptography;
using System.Text;

using ArchLucid.Application.Budgeting;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Billing;
using ArchLucid.Core.Budgeting;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.Tenancy;
using ArchLucid.Persistence.Billing;
using ArchLucid.Persistence.Billing.Stripe;

using FluentAssertions;

using Microsoft.Extensions.Options;

using Moq;

using Stripe;

namespace ArchLucid.Persistence.Tests.Billing;

[Trait("Category", "Unit")]
public sealed class StripeBillingProviderWalletWebhookTests
{
  [Fact]
  public async Task HandleWebhookAsync_wallet_payment_intent_missing_tenant_id_marks_failed_without_credit()
  {
    byte[] keyMaterial = new byte[32];
    Array.Fill(keyMaterial, (byte)11);
    string signingSecret = "whsec_" + Convert.ToBase64String(keyMaterial);

    BillingOptions billing = new()
    {
      Provider = BillingProviderNames.Stripe,
      Stripe = new StripeBillingOptions { WebhookSigningSecret = signingSecret }
    };

    TestMonitor<BillingOptions> monitor = new(billing);
    Mock<IBillingLedger> ledger = new();
    ledger
      .Setup(l => l.TryInsertWebhookEventAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(),
        It.IsAny<string>(), It.IsAny<CancellationToken>()))
      .ReturnsAsync(true);

    Mock<ITenantRepository> tenants = new();
    Mock<IAuditService> audit = new();
    BillingWebhookTrialActivator activator = new(ledger.Object, tenants.Object, audit.Object);
    Mock<IMarketplaceChangePlanWebhookMutationHandler> changePlan = new();
    StripeBillingSubscriptionWebhookProcessor subscriptionProcessor =
      new(ledger.Object, activator, changePlan.Object, audit.Object);

    Mock<ILlmTenantWalletStripeWebhookProcessor> walletProcessor = new();
    Mock<ILlmTenantWalletRepository> walletRepository = new();
    walletRepository
      .Setup(r => r.TryInsertStripeWebhookIdempotencyAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
      .ReturnsAsync(true);

    Mock<IBillingWebhookReplayGuard> replayGuard = new();
    replayGuard
      .Setup(g => g.HasSeenAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
      .ReturnsAsync(false);

    StripeBillingProvider sut = new(
      monitor,
      ledger.Object,
      replayGuard.Object,
      subscriptionProcessor,
      walletProcessor.Object,
      walletRepository.Object,
      new StripeLinkedCustomerResolver(ledger.Object, monitor));

    const string eventId = "evt_wallet_missing_tenant";
    PaymentIntent intent = new()
    {
        Id = "pi_missing_tenant",
        Amount = 1000,
        AmountReceived = 1000,
        Metadata = new Dictionary<string, string> { { "purpose", "llm_wallet_refill" } },
    };

    Event stripeEvent = new()
    {
        Id = eventId,
        Type = "payment_intent.succeeded",
        ApiVersion = "2025-08-27.basil",
        Data = new EventData { Object = intent },
    };

    string json = stripeEvent.ToJson();

    string signature = BuildStripeV1Signature(signingSecret, json);

    Func<Task> act = () => sut.HandleWebhookAsync(
      new BillingWebhookInbound
      {
        RawBody = json,
        StripeSignatureHeader = signature,
        StripeWebhookRoute = StripeBillingWebhookRoute.Wallet
      },
      CancellationToken.None);

    await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("*tenant_id*");

    walletProcessor.Verify(
      p => p.ProcessPaymentIntentEventAsync(
        It.IsAny<string>(),
        It.IsAny<string>(),
        It.IsAny<string?>(),
        It.IsAny<long>(),
        It.IsAny<string?>(),
        It.IsAny<Guid>(),
        It.IsAny<CancellationToken>()),
      Times.Never);

    ledger.Verify(
      l => l.MarkWebhookProcessedAsync(eventId, "Failed", It.IsAny<CancellationToken>()),
      Times.Once);

    replayGuard.Verify(
      g => g.RememberAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
      Times.Never);
  }

  [Fact]
  public async Task HandleWebhookAsync_wallet_payment_intent_without_wallet_purpose_succeeds_without_credit()
  {
    byte[] keyMaterial = new byte[32];
    Array.Fill(keyMaterial, (byte)12);
    string signingSecret = "whsec_" + Convert.ToBase64String(keyMaterial);

    BillingOptions billing = new()
    {
      Provider = BillingProviderNames.Stripe,
      Stripe = new StripeBillingOptions { WebhookSigningSecret = signingSecret }
    };

    TestMonitor<BillingOptions> monitor = new(billing);
    Mock<IBillingLedger> ledger = new();
    ledger
      .Setup(l => l.TryInsertWebhookEventAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(),
        It.IsAny<string>(), It.IsAny<CancellationToken>()))
      .ReturnsAsync(true);

    Mock<ITenantRepository> tenants = new();
    Mock<IAuditService> audit = new();
    BillingWebhookTrialActivator activator = new(ledger.Object, tenants.Object, audit.Object);
    Mock<IMarketplaceChangePlanWebhookMutationHandler> changePlan = new();
    StripeBillingSubscriptionWebhookProcessor subscriptionProcessor =
      new(ledger.Object, activator, changePlan.Object, audit.Object);

    Mock<ILlmTenantWalletStripeWebhookProcessor> walletProcessor = new();
    Mock<ILlmTenantWalletRepository> walletRepository = new();

    Mock<IBillingWebhookReplayGuard> replayGuard = new();
    replayGuard
      .Setup(g => g.HasSeenAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
      .ReturnsAsync(false);

    StripeBillingProvider sut = new(
      monitor,
      ledger.Object,
      replayGuard.Object,
      subscriptionProcessor,
      walletProcessor.Object,
      walletRepository.Object,
      new StripeLinkedCustomerResolver(ledger.Object, monitor));

    PaymentIntent intent = new()
    {
        Id = "pi_subscription_route",
        Amount = 2500,
        AmountReceived = 2500,
        Metadata = new Dictionary<string, string> { { "purpose", "subscription_checkout" } },
    };

    Event stripeEvent = new()
    {
        Id = "evt_wallet_wrong_purpose",
        Type = "payment_intent.succeeded",
        ApiVersion = "2025-08-27.basil",
        Data = new EventData { Object = intent },
    };

    string json = stripeEvent.ToJson();
    string signature = BuildStripeV1Signature(signingSecret, json);

    BillingWebhookHandleResult result = await sut.HandleWebhookAsync(
      new BillingWebhookInbound
      {
        RawBody = json,
        StripeSignatureHeader = signature,
        StripeWebhookRoute = StripeBillingWebhookRoute.Wallet
      },
      CancellationToken.None);

    result.Succeeded.Should().BeTrue();
    walletProcessor.Verify(
      p => p.ProcessPaymentIntentEventAsync(
        It.IsAny<string>(),
        It.IsAny<string>(),
        It.IsAny<string?>(),
        It.IsAny<long>(),
        It.IsAny<string?>(),
        It.IsAny<Guid>(),
        It.IsAny<CancellationToken>()),
      Times.Never);
    walletRepository.Verify(
      r => r.TryInsertStripeWebhookIdempotencyAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
      Times.Never);
  }

  [Fact]
  public async Task HandleWebhookAsync_wallet_payment_intent_missing_purpose_key_skips_idempotency_insert()
  {
    byte[] keyMaterial = new byte[32];
    Array.Fill(keyMaterial, (byte)13);
    string signingSecret = "whsec_" + Convert.ToBase64String(keyMaterial);

    BillingOptions billing = new()
    {
      Provider = BillingProviderNames.Stripe,
      Stripe = new StripeBillingOptions { WebhookSigningSecret = signingSecret }
    };

    TestMonitor<BillingOptions> monitor = new(billing);
    Mock<IBillingLedger> ledger = new();
    ledger
      .Setup(l => l.TryInsertWebhookEventAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(),
        It.IsAny<string>(), It.IsAny<CancellationToken>()))
      .ReturnsAsync(true);

    Mock<ITenantRepository> tenants = new();
    Mock<IAuditService> audit = new();
    BillingWebhookTrialActivator activator = new(ledger.Object, tenants.Object, audit.Object);
    Mock<IMarketplaceChangePlanWebhookMutationHandler> changePlan = new();
    StripeBillingSubscriptionWebhookProcessor subscriptionProcessor =
      new(ledger.Object, activator, changePlan.Object, audit.Object);

    Mock<ILlmTenantWalletStripeWebhookProcessor> walletProcessor = new();
    Mock<ILlmTenantWalletRepository> walletRepository = new();

    Mock<IBillingWebhookReplayGuard> replayGuard = new();
    replayGuard
      .Setup(g => g.HasSeenAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
      .ReturnsAsync(false);

    StripeBillingProvider sut = new(
      monitor,
      ledger.Object,
      replayGuard.Object,
      subscriptionProcessor,
      walletProcessor.Object,
      walletRepository.Object,
      new StripeLinkedCustomerResolver(ledger.Object, monitor));

    PaymentIntent intent = new()
    {
        Id = "pi_missing_purpose_key",
        Amount = 2500,
        AmountReceived = 2500,
        Metadata = new Dictionary<string, string> { { "tenant_id", Guid.NewGuid().ToString("D") } },
    };

    Event stripeEvent = new()
    {
        Id = "evt_wallet_missing_purpose_key",
        Type = "payment_intent.succeeded",
        ApiVersion = "2025-08-27.basil",
        Data = new EventData { Object = intent },
    };

    string json = stripeEvent.ToJson();
    string signature = BuildStripeV1Signature(signingSecret, json);

    BillingWebhookHandleResult result = await sut.HandleWebhookAsync(
      new BillingWebhookInbound
      {
        RawBody = json,
        StripeSignatureHeader = signature,
        StripeWebhookRoute = StripeBillingWebhookRoute.Wallet
      },
      CancellationToken.None);

    result.Succeeded.Should().BeTrue();
    walletRepository.Verify(
      r => r.TryInsertStripeWebhookIdempotencyAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
      Times.Never);
  }

  [Fact]
  public async Task HandleWebhookAsync_wallet_payment_intent_created_succeeds_without_credit()
  {
    byte[] keyMaterial = new byte[32];
    Array.Fill(keyMaterial, (byte)15);
    string signingSecret = "whsec_" + Convert.ToBase64String(keyMaterial);

    BillingOptions billing = new()
    {
      Provider = BillingProviderNames.Stripe,
      Stripe = new StripeBillingOptions { WebhookSigningSecret = signingSecret }
    };

    TestMonitor<BillingOptions> monitor = new(billing);
    Mock<IBillingLedger> ledger = new();
    ledger
      .Setup(l => l.TryInsertWebhookEventAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(),
        It.IsAny<string>(), It.IsAny<CancellationToken>()))
      .ReturnsAsync(true);

    Mock<ITenantRepository> tenants = new();
    Mock<IAuditService> audit = new();
    BillingWebhookTrialActivator activator = new(ledger.Object, tenants.Object, audit.Object);
    Mock<IMarketplaceChangePlanWebhookMutationHandler> changePlan = new();
    StripeBillingSubscriptionWebhookProcessor subscriptionProcessor =
      new(ledger.Object, activator, changePlan.Object, audit.Object);

    Mock<ILlmTenantWalletStripeWebhookProcessor> walletProcessor = new();
    Mock<ILlmTenantWalletRepository> walletRepository = new();
    walletRepository
      .Setup(r => r.TryInsertStripeWebhookIdempotencyAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
      .ReturnsAsync(true);

    Mock<IBillingWebhookReplayGuard> replayGuard = new();
    replayGuard
      .Setup(g => g.HasSeenAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
      .ReturnsAsync(false);

    StripeBillingProvider sut = new(
      monitor,
      ledger.Object,
      replayGuard.Object,
      subscriptionProcessor,
      walletProcessor.Object,
      walletRepository.Object,
      new StripeLinkedCustomerResolver(ledger.Object, monitor));

    PaymentIntent intent = new()
    {
        Id = "pi_created_only",
        Amount = 2500,
        Metadata = new Dictionary<string, string>
        {
            { "purpose", "llm_wallet_refill" },
            { "tenant_id", Guid.NewGuid().ToString("D") },
        },
    };

    Event stripeEvent = new()
    {
        Id = "evt_wallet_created",
        Type = "payment_intent.created",
        ApiVersion = "2025-08-27.basil",
        Data = new EventData { Object = intent },
    };

    string json = stripeEvent.ToJson();
    string signature = BuildStripeV1Signature(signingSecret, json);

    BillingWebhookHandleResult result = await sut.HandleWebhookAsync(
      new BillingWebhookInbound
      {
        RawBody = json,
        StripeSignatureHeader = signature,
        StripeWebhookRoute = StripeBillingWebhookRoute.Wallet
      },
      CancellationToken.None);

    result.Succeeded.Should().BeTrue();
    walletProcessor.Verify(
      p => p.ProcessPaymentIntentEventAsync(
        "payment_intent.created",
        "pi_created_only",
        It.IsAny<string?>(),
        2500,
        It.IsAny<string?>(),
        It.IsAny<Guid>(),
        It.IsAny<CancellationToken>()),
      Times.Once);
  }

  [Fact]
  public async Task HandleWebhookAsync_wallet_route_accepts_signature_when_only_shared_webhook_signing_secret_configured()
  {
    byte[] keyMaterial = new byte[32];
    Array.Fill(keyMaterial, (byte)16);
    string signingSecret = "whsec_" + Convert.ToBase64String(keyMaterial);

    BillingOptions billing = new()
    {
      Provider = BillingProviderNames.Stripe,
      Stripe = new StripeBillingOptions { WebhookSigningSecret = signingSecret, WalletWebhookSigningSecret = null }
    };

    TestMonitor<BillingOptions> monitor = new(billing);
    Mock<IBillingLedger> ledger = new();
    ledger
      .Setup(l => l.TryInsertWebhookEventAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(),
        It.IsAny<string>(), It.IsAny<CancellationToken>()))
      .ReturnsAsync(true);

    Mock<ITenantRepository> tenants = new();
    Mock<IAuditService> audit = new();
    BillingWebhookTrialActivator activator = new(ledger.Object, tenants.Object, audit.Object);
    Mock<IMarketplaceChangePlanWebhookMutationHandler> changePlan = new();
    StripeBillingSubscriptionWebhookProcessor subscriptionProcessor =
      new(ledger.Object, activator, changePlan.Object, audit.Object);

    StripeBillingProvider sut = StripeBillingProviderTestSupport.CreateSut(monitor, ledger, subscriptionProcessor, changePlan);

    Event stripeEvent = new()
    {
        Id = "evt_wallet_shared_secret",
        Type = "ping",
        ApiVersion = "2025-08-27.basil",
    };

    string json = stripeEvent.ToJson();
    string signature = BuildStripeV1Signature(signingSecret, json);

    BillingWebhookHandleResult result = await sut.HandleWebhookAsync(
      new BillingWebhookInbound
      {
        RawBody = json,
        StripeSignatureHeader = signature,
        StripeWebhookRoute = StripeBillingWebhookRoute.Wallet
      },
      CancellationToken.None);

    result.Succeeded.Should().BeTrue();
  }

  [Fact]
  public async Task HandleWebhookAsync_wallet_ping_succeeds_without_wallet_processor_dispatch()
  {
    byte[] keyMaterial = new byte[32];
    Array.Fill(keyMaterial, (byte)16);
    string signingSecret = "whsec_" + Convert.ToBase64String(keyMaterial);

    BillingOptions billing = new()
    {
      Provider = BillingProviderNames.Stripe,
      Stripe = new StripeBillingOptions { WebhookSigningSecret = signingSecret, WalletWebhookSigningSecret = null }
    };

    TestMonitor<BillingOptions> monitor = new(billing);
    Mock<IBillingLedger> ledger = new();
    ledger
      .Setup(l => l.TryInsertWebhookEventAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(),
        It.IsAny<string>(), It.IsAny<CancellationToken>()))
      .ReturnsAsync(true);
    ledger
      .Setup(l => l.MarkWebhookProcessedAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
      .Returns(Task.CompletedTask);

    Mock<ITenantRepository> tenants = new();
    Mock<IAuditService> audit = new();
    BillingWebhookTrialActivator activator = new(ledger.Object, tenants.Object, audit.Object);
    Mock<IMarketplaceChangePlanWebhookMutationHandler> changePlan = new();
    StripeBillingSubscriptionWebhookProcessor subscriptionProcessor =
      new(ledger.Object, activator, changePlan.Object, audit.Object);

    Mock<ILlmTenantWalletStripeWebhookProcessor> walletProcessor = new();
    Mock<ILlmTenantWalletRepository> walletRepository = new();

    Mock<IBillingWebhookReplayGuard> replayGuard = new();
    replayGuard
      .Setup(g => g.HasSeenAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
      .ReturnsAsync(false);
    replayGuard
      .Setup(g => g.RememberAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
      .Returns(Task.CompletedTask);

    StripeBillingProvider sut = new(
      monitor,
      ledger.Object,
      replayGuard.Object,
      subscriptionProcessor,
      walletProcessor.Object,
      walletRepository.Object,
      new StripeLinkedCustomerResolver(ledger.Object, monitor));

    Event stripeEvent = new()
    {
        Id = "evt_wallet_ping_only",
        Type = "ping",
        ApiVersion = "2025-08-27.basil",
    };

    string json = stripeEvent.ToJson();
    string signature = BuildStripeV1Signature(signingSecret, json);

    BillingWebhookHandleResult result = await sut.HandleWebhookAsync(
      new BillingWebhookInbound
      {
        RawBody = json,
        StripeSignatureHeader = signature,
        StripeWebhookRoute = StripeBillingWebhookRoute.Wallet
      },
      CancellationToken.None);

    result.Succeeded.Should().BeTrue();
    walletProcessor.Verify(
      p => p.ProcessPaymentIntentEventAsync(
        It.IsAny<string>(),
        It.IsAny<string>(),
        It.IsAny<string?>(),
        It.IsAny<long>(),
        It.IsAny<string?>(),
        It.IsAny<Guid>(),
        It.IsAny<CancellationToken>()),
      Times.Never);
  }

  [Fact]
  public async Task HandleWebhookAsync_wallet_payment_intent_missing_purpose_metadata_succeeds_without_credit()
  {
    byte[] keyMaterial = new byte[32];
    Array.Fill(keyMaterial, (byte)13);
    string signingSecret = "whsec_" + Convert.ToBase64String(keyMaterial);

    BillingOptions billing = new()
    {
      Provider = BillingProviderNames.Stripe,
      Stripe = new StripeBillingOptions { WebhookSigningSecret = signingSecret }
    };

    TestMonitor<BillingOptions> monitor = new(billing);
    Mock<IBillingLedger> ledger = new();
    ledger
      .Setup(l => l.TryInsertWebhookEventAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(),
        It.IsAny<string>(), It.IsAny<CancellationToken>()))
      .ReturnsAsync(true);

    Mock<ITenantRepository> tenants = new();
    Mock<IAuditService> audit = new();
    BillingWebhookTrialActivator activator = new(ledger.Object, tenants.Object, audit.Object);
    Mock<IMarketplaceChangePlanWebhookMutationHandler> changePlan = new();
    StripeBillingSubscriptionWebhookProcessor subscriptionProcessor =
      new(ledger.Object, activator, changePlan.Object, audit.Object);

    Mock<ILlmTenantWalletStripeWebhookProcessor> walletProcessor = new();
    Mock<ILlmTenantWalletRepository> walletRepository = new();

    Mock<IBillingWebhookReplayGuard> replayGuard = new();
    replayGuard
      .Setup(g => g.HasSeenAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
      .ReturnsAsync(false);

    StripeBillingProvider sut = new(
      monitor,
      ledger.Object,
      replayGuard.Object,
      subscriptionProcessor,
      walletProcessor.Object,
      walletRepository.Object,
      new StripeLinkedCustomerResolver(ledger.Object, monitor));

    PaymentIntent intent = new()
    {
        Id = "pi_no_purpose",
        Amount = 1500,
        AmountReceived = 1500,
        Metadata = new Dictionary<string, string> { { "tenant_id", Guid.NewGuid().ToString() } },
    };

    Event stripeEvent = new()
    {
        Id = "evt_wallet_missing_purpose",
        Type = "payment_intent.succeeded",
        ApiVersion = "2025-08-27.basil",
        Data = new EventData { Object = intent },
    };

    string json = stripeEvent.ToJson();
    string signature = BuildStripeV1Signature(signingSecret, json);

    BillingWebhookHandleResult result = await sut.HandleWebhookAsync(
      new BillingWebhookInbound
      {
        RawBody = json,
        StripeSignatureHeader = signature,
        StripeWebhookRoute = StripeBillingWebhookRoute.Wallet
      },
      CancellationToken.None);

    result.Succeeded.Should().BeTrue();
    walletProcessor.Verify(
      p => p.ProcessPaymentIntentEventAsync(
        It.IsAny<string>(),
        It.IsAny<string>(),
        It.IsAny<string?>(),
        It.IsAny<long>(),
        It.IsAny<string?>(),
        It.IsAny<Guid>(),
        It.IsAny<CancellationToken>()),
      Times.Never);
  }

  [Fact]
  public async Task HandleWebhookAsync_wallet_payment_intent_with_padded_purpose_metadata_credits_wallet()
  {
    byte[] keyMaterial = new byte[32];
    Array.Fill(keyMaterial, (byte)15);
    string signingSecret = "whsec_" + Convert.ToBase64String(keyMaterial);

    BillingOptions billing = new()
    {
      Provider = BillingProviderNames.Stripe,
      Stripe = new StripeBillingOptions { WebhookSigningSecret = signingSecret }
    };

    TestMonitor<BillingOptions> monitor = new(billing);
    Mock<IBillingLedger> ledger = new();
    ledger
      .Setup(l => l.TryInsertWebhookEventAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(),
        It.IsAny<string>(), It.IsAny<CancellationToken>()))
      .ReturnsAsync(true);
    ledger
      .Setup(l => l.MarkWebhookProcessedAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
      .Returns(Task.CompletedTask);

    Mock<ITenantRepository> tenants = new();
    Mock<IAuditService> audit = new();
    BillingWebhookTrialActivator activator = new(ledger.Object, tenants.Object, audit.Object);
    Mock<IMarketplaceChangePlanWebhookMutationHandler> changePlan = new();
    StripeBillingSubscriptionWebhookProcessor subscriptionProcessor =
      new(ledger.Object, activator, changePlan.Object, audit.Object);

    Mock<ILlmTenantWalletStripeWebhookProcessor> walletProcessor = new();
    Mock<ILlmTenantWalletRepository> walletRepository = new();
    walletRepository
      .Setup(r => r.TryInsertStripeWebhookIdempotencyAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
      .ReturnsAsync(true);

    Mock<IBillingWebhookReplayGuard> replayGuard = new();
    replayGuard
      .Setup(g => g.HasSeenAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
      .ReturnsAsync(false);
    replayGuard
      .Setup(g => g.RememberAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
      .Returns(Task.CompletedTask);

    StripeBillingProvider sut = new(
      monitor,
      ledger.Object,
      replayGuard.Object,
      subscriptionProcessor,
      walletProcessor.Object,
      walletRepository.Object,
      new StripeLinkedCustomerResolver(ledger.Object, monitor));

    Guid tenantId = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");
    PaymentIntent intent = new()
    {
        Id = "pi_padded_purpose",
        Amount = 3000,
        AmountReceived = 2500,
        Metadata = new Dictionary<string, string>
        {
            { "purpose", " llm_wallet_refill " },
            { "tenant_id", tenantId.ToString("D") },
        },
    };

    Event stripeEvent = new()
    {
        Id = "evt_wallet_padded_purpose",
        Type = "payment_intent.succeeded",
        ApiVersion = "2025-08-27.basil",
        Data = new EventData { Object = intent },
    };

    string json = stripeEvent.ToJson();
    string signature = BuildStripeV1Signature(signingSecret, json);

    BillingWebhookHandleResult result = await sut.HandleWebhookAsync(
      new BillingWebhookInbound
      {
        RawBody = json,
        StripeSignatureHeader = signature,
        StripeWebhookRoute = StripeBillingWebhookRoute.Wallet
      },
      CancellationToken.None);

    result.Succeeded.Should().BeTrue();
    walletProcessor.Verify(
      p => p.ProcessPaymentIntentEventAsync(
        "payment_intent.succeeded",
        "pi_padded_purpose",
        tenantId.ToString("D"),
        2500L,
        null,
        It.IsAny<Guid>(),
        It.IsAny<CancellationToken>()),
      Times.Once);
  }

  [Fact]
  public async Task HandleWebhookAsync_wallet_payment_intent_with_padded_correlation_id_preserves_correlation()
  {
    byte[] keyMaterial = new byte[32];
    Array.Fill(keyMaterial, (byte)16);
    string signingSecret = "whsec_" + Convert.ToBase64String(keyMaterial);

    BillingOptions billing = new()
    {
      Provider = BillingProviderNames.Stripe,
      Stripe = new StripeBillingOptions { WebhookSigningSecret = signingSecret }
    };

    TestMonitor<BillingOptions> monitor = new(billing);
    Mock<IBillingLedger> ledger = new();
    ledger
      .Setup(l => l.TryInsertWebhookEventAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(),
        It.IsAny<string>(), It.IsAny<CancellationToken>()))
      .ReturnsAsync(true);
    ledger
      .Setup(l => l.MarkWebhookProcessedAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
      .Returns(Task.CompletedTask);

    Mock<ITenantRepository> tenants = new();
    Mock<IAuditService> audit = new();
    BillingWebhookTrialActivator activator = new(ledger.Object, tenants.Object, audit.Object);
    Mock<IMarketplaceChangePlanWebhookMutationHandler> changePlan = new();
    StripeBillingSubscriptionWebhookProcessor subscriptionProcessor =
      new(ledger.Object, activator, changePlan.Object, audit.Object);

    Mock<ILlmTenantWalletStripeWebhookProcessor> walletProcessor = new();
    Mock<ILlmTenantWalletRepository> walletRepository = new();
    walletRepository
      .Setup(r => r.TryInsertStripeWebhookIdempotencyAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
      .ReturnsAsync(true);

    Mock<IBillingWebhookReplayGuard> replayGuard = new();
    replayGuard
      .Setup(g => g.HasSeenAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
      .ReturnsAsync(false);
    replayGuard
      .Setup(g => g.RememberAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
      .Returns(Task.CompletedTask);

    StripeBillingProvider sut = new(
      monitor,
      ledger.Object,
      replayGuard.Object,
      subscriptionProcessor,
      walletProcessor.Object,
      walletRepository.Object,
      new StripeLinkedCustomerResolver(ledger.Object, monitor));

    Guid tenantId = Guid.Parse("cccccccc-dddd-eeee-ffff-111111111111");
    Guid correlationId = Guid.Parse("dddddddd-eeee-ffff-1111-222222222222");
    PaymentIntent intent = new()
    {
        Id = "pi_padded_correlation",
        Amount = 500,
        AmountReceived = 500,
        Metadata = new Dictionary<string, string>
        {
            { "purpose", "llm_wallet_refill" },
            { "tenant_id", tenantId.ToString("D") },
            { "correlation_id", $" {correlationId:D} " },
        },
    };

    Event stripeEvent = new()
    {
        Id = "evt_wallet_padded_correlation",
        Type = "payment_intent.succeeded",
        ApiVersion = "2025-08-27.basil",
        Data = new EventData { Object = intent },
    };

    string json = stripeEvent.ToJson();
    string signature = BuildStripeV1Signature(signingSecret, json);

    BillingWebhookHandleResult result = await sut.HandleWebhookAsync(
      new BillingWebhookInbound
      {
        RawBody = json,
        StripeSignatureHeader = signature,
        StripeWebhookRoute = StripeBillingWebhookRoute.Wallet
      },
      CancellationToken.None);

    result.Succeeded.Should().BeTrue();
    walletProcessor.Verify(
      p => p.ProcessPaymentIntentEventAsync(
        "payment_intent.succeeded",
        "pi_padded_correlation",
        tenantId.ToString("D"),
        500L,
        null,
        correlationId,
        It.IsAny<CancellationToken>()),
      Times.Once);
  }

  [Fact]
  public async Task HandleWebhookAsync_wallet_skips_processor_when_stripe_idempotency_insert_returns_false()
  {
    byte[] keyMaterial = new byte[32];
    Array.Fill(keyMaterial, (byte)16);
    string signingSecret = "whsec_" + Convert.ToBase64String(keyMaterial);

    BillingOptions billing = new()
    {
      Provider = BillingProviderNames.Stripe,
      Stripe = new StripeBillingOptions { WebhookSigningSecret = signingSecret }
    };

    TestMonitor<BillingOptions> monitor = new(billing);
    Mock<IBillingLedger> ledger = new();
    ledger
      .Setup(l => l.TryInsertWebhookEventAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(),
        It.IsAny<string>(), It.IsAny<CancellationToken>()))
      .ReturnsAsync(true);
    ledger
      .Setup(l => l.MarkWebhookProcessedAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
      .Returns(Task.CompletedTask);

    Mock<ITenantRepository> tenants = new();
    Mock<IAuditService> audit = new();
    BillingWebhookTrialActivator activator = new(ledger.Object, tenants.Object, audit.Object);
    Mock<IMarketplaceChangePlanWebhookMutationHandler> changePlan = new();
    StripeBillingSubscriptionWebhookProcessor subscriptionProcessor =
      new(ledger.Object, activator, changePlan.Object, audit.Object);

    Mock<ILlmTenantWalletStripeWebhookProcessor> walletProcessor = new();
    Mock<ILlmTenantWalletRepository> walletRepository = new();
    walletRepository
      .Setup(r => r.TryInsertStripeWebhookIdempotencyAsync("evt_wallet_idempotent", It.IsAny<string>(), It.IsAny<CancellationToken>()))
      .ReturnsAsync(false);
    walletRepository
      .Setup(r => r.LedgerContainsPaymentIntentAsync("pi_idempotent_skip", It.IsAny<CancellationToken>()))
      .ReturnsAsync(true);

    Mock<IBillingWebhookReplayGuard> replayGuard = new();
    replayGuard
      .Setup(g => g.HasSeenAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
      .ReturnsAsync(false);
    replayGuard
      .Setup(g => g.RememberAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
      .Returns(Task.CompletedTask);

    StripeBillingProvider sut = new(
      monitor,
      ledger.Object,
      replayGuard.Object,
      subscriptionProcessor,
      walletProcessor.Object,
      walletRepository.Object,
      new StripeLinkedCustomerResolver(ledger.Object, monitor));

    Guid tenantId = Guid.Parse("11111111-2222-3333-4444-555555555555");
    PaymentIntent intent = new()
    {
        Id = "pi_idempotent_skip",
        Amount = 1000,
        AmountReceived = 1000,
        Metadata = new Dictionary<string, string>
        {
            { "purpose", "llm_wallet_refill" },
            { "tenant_id", tenantId.ToString("D") },
        },
    };

    Event stripeEvent = new()
    {
        Id = "evt_wallet_idempotent",
        Type = "payment_intent.succeeded",
        ApiVersion = "2025-08-27.basil",
        Data = new EventData { Object = intent },
    };

    string json = stripeEvent.ToJson();
    string signature = BuildStripeV1Signature(signingSecret, json);

    BillingWebhookHandleResult result = await sut.HandleWebhookAsync(
      new BillingWebhookInbound
      {
        RawBody = json,
        StripeSignatureHeader = signature,
        StripeWebhookRoute = StripeBillingWebhookRoute.Wallet
      },
      CancellationToken.None);

    result.Succeeded.Should().BeTrue();
    walletProcessor.Verify(
      p => p.ProcessPaymentIntentEventAsync(
        It.IsAny<string>(),
        It.IsAny<string>(),
        It.IsAny<string?>(),
        It.IsAny<long>(),
        It.IsAny<string?>(),
        It.IsAny<Guid>(),
        It.IsAny<CancellationToken>()),
      Times.Never);
  }

  [Fact]
  public async Task HandleWebhookAsync_wallet_retries_processor_when_idempotency_row_exists_but_payment_intent_not_credited()
  {
    byte[] keyMaterial = new byte[32];
    Array.Fill(keyMaterial, (byte)18);
    string signingSecret = "whsec_" + Convert.ToBase64String(keyMaterial);

    BillingOptions billing = new()
    {
      Provider = BillingProviderNames.Stripe,
      Stripe = new StripeBillingOptions { WebhookSigningSecret = signingSecret }
    };

    TestMonitor<BillingOptions> monitor = new(billing);
    Mock<IBillingLedger> ledger = new();
    ledger
      .Setup(l => l.TryInsertWebhookEventAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(),
        It.IsAny<string>(), It.IsAny<CancellationToken>()))
      .ReturnsAsync(false);
    ledger
      .Setup(l => l.GetWebhookEventResultStatusAsync("evt_wallet_retry_credit", It.IsAny<CancellationToken>()))
      .ReturnsAsync("Failed");
    ledger
      .Setup(l => l.MarkWebhookProcessedAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
      .Returns(Task.CompletedTask);

    Mock<ITenantRepository> tenants = new();
    Mock<IAuditService> audit = new();
    BillingWebhookTrialActivator activator = new(ledger.Object, tenants.Object, audit.Object);
    Mock<IMarketplaceChangePlanWebhookMutationHandler> changePlan = new();
    StripeBillingSubscriptionWebhookProcessor subscriptionProcessor =
      new(ledger.Object, activator, changePlan.Object, audit.Object);

    Mock<ILlmTenantWalletStripeWebhookProcessor> walletProcessor = new();
    Mock<ILlmTenantWalletRepository> walletRepository = new();
    walletRepository
      .Setup(r => r.TryInsertStripeWebhookIdempotencyAsync("evt_wallet_retry_credit", It.IsAny<string>(), It.IsAny<CancellationToken>()))
      .ReturnsAsync(false);
    walletRepository
      .Setup(r => r.LedgerContainsPaymentIntentAsync("pi_retry_credit", It.IsAny<CancellationToken>()))
      .ReturnsAsync(false);

    Mock<IBillingWebhookReplayGuard> replayGuard = new();
    replayGuard
      .Setup(g => g.HasSeenAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
      .ReturnsAsync(false);
    replayGuard
      .Setup(g => g.RememberAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
      .Returns(Task.CompletedTask);

    StripeBillingProvider sut = new(
      monitor,
      ledger.Object,
      replayGuard.Object,
      subscriptionProcessor,
      walletProcessor.Object,
      walletRepository.Object,
      new StripeLinkedCustomerResolver(ledger.Object, monitor));

    Guid tenantId = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");
    PaymentIntent intent = new()
    {
        Id = "pi_retry_credit",
        Amount = 2500,
        AmountReceived = 2500,
        Metadata = new Dictionary<string, string>
        {
            { "purpose", "llm_wallet_refill" },
            { "tenant_id", tenantId.ToString("D") },
        },
    };

    Event stripeEvent = new()
    {
        Id = "evt_wallet_retry_credit",
        Type = "payment_intent.succeeded",
        ApiVersion = "2025-08-27.basil",
        Data = new EventData { Object = intent },
    };

    string json = stripeEvent.ToJson();
    string signature = BuildStripeV1Signature(signingSecret, json);

    BillingWebhookHandleResult result = await sut.HandleWebhookAsync(
      new BillingWebhookInbound
      {
        RawBody = json,
        StripeSignatureHeader = signature,
        StripeWebhookRoute = StripeBillingWebhookRoute.Wallet
      },
      CancellationToken.None);

    result.Succeeded.Should().BeTrue();
    walletProcessor.Verify(
      p => p.ProcessPaymentIntentEventAsync(
        "payment_intent.succeeded",
        "pi_retry_credit",
        tenantId.ToString("D"),
        2500L,
        null,
        It.IsAny<Guid>(),
        It.IsAny<CancellationToken>()),
      Times.Once);
  }

  [Fact]
  public async Task HandleWebhookAsync_wallet_without_correlation_metadata_passes_non_empty_correlation_to_processor()
  {
    byte[] keyMaterial = new byte[32];
    Array.Fill(keyMaterial, (byte)17);
    string signingSecret = "whsec_" + Convert.ToBase64String(keyMaterial);

    BillingOptions billing = new()
    {
      Provider = BillingProviderNames.Stripe,
      Stripe = new StripeBillingOptions { WebhookSigningSecret = signingSecret }
    };

    TestMonitor<BillingOptions> monitor = new(billing);
    Mock<IBillingLedger> ledger = new();
    ledger
      .Setup(l => l.TryInsertWebhookEventAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(),
        It.IsAny<string>(), It.IsAny<CancellationToken>()))
      .ReturnsAsync(true);
    ledger
      .Setup(l => l.MarkWebhookProcessedAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
      .Returns(Task.CompletedTask);

    Mock<ITenantRepository> tenants = new();
    Mock<IAuditService> audit = new();
    BillingWebhookTrialActivator activator = new(ledger.Object, tenants.Object, audit.Object);
    Mock<IMarketplaceChangePlanWebhookMutationHandler> changePlan = new();
    StripeBillingSubscriptionWebhookProcessor subscriptionProcessor =
      new(ledger.Object, activator, changePlan.Object, audit.Object);

    Guid capturedCorrelation = Guid.Empty;
    Mock<ILlmTenantWalletStripeWebhookProcessor> walletProcessor = new();
    walletProcessor
      .Setup(p => p.ProcessPaymentIntentEventAsync(
        It.IsAny<string>(),
        It.IsAny<string>(),
        It.IsAny<string?>(),
        It.IsAny<long>(),
        It.IsAny<string?>(),
        It.IsAny<Guid>(),
        It.IsAny<CancellationToken>()))
      .Callback<string, string, string?, long, string?, Guid, CancellationToken>(
        (_, _, _, _, _, correlation, _) => capturedCorrelation = correlation)
      .Returns(Task.CompletedTask);

    Mock<ILlmTenantWalletRepository> walletRepository = new();
    walletRepository
      .Setup(r => r.TryInsertStripeWebhookIdempotencyAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
      .ReturnsAsync(true);

    Mock<IBillingWebhookReplayGuard> replayGuard = new();
    replayGuard
      .Setup(g => g.HasSeenAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
      .ReturnsAsync(false);
    replayGuard
      .Setup(g => g.RememberAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
      .Returns(Task.CompletedTask);

    StripeBillingProvider sut = new(
      monitor,
      ledger.Object,
      replayGuard.Object,
      subscriptionProcessor,
      walletProcessor.Object,
      walletRepository.Object,
      new StripeLinkedCustomerResolver(ledger.Object, monitor));

    Guid tenantId = Guid.Parse("aaaaaaaa-1111-2222-3333-444444444444");
    PaymentIntent intent = new()
    {
        Id = "pi_no_correlation",
        Amount = 1500,
        AmountReceived = 1500,
        Metadata = new Dictionary<string, string>
        {
            { "purpose", "llm_wallet_refill" },
            { "tenant_id", tenantId.ToString("D") },
        },
    };

    Event stripeEvent = new()
    {
        Id = "evt_wallet_no_correlation",
        Type = "payment_intent.succeeded",
        ApiVersion = "2025-08-27.basil",
        Data = new EventData { Object = intent },
    };

    string json = stripeEvent.ToJson();
    string signature = BuildStripeV1Signature(signingSecret, json);

    BillingWebhookHandleResult result = await sut.HandleWebhookAsync(
      new BillingWebhookInbound
      {
        RawBody = json,
        StripeSignatureHeader = signature,
        StripeWebhookRoute = StripeBillingWebhookRoute.Wallet
      },
      CancellationToken.None);

    result.Succeeded.Should().BeTrue();
    capturedCorrelation.Should().NotBe(Guid.Empty);
  }

  [Fact]
  public async Task HandleWebhookAsync_wallet_malformed_correlation_metadata_generates_fresh_correlation()
  {
    byte[] keyMaterial = new byte[32];
    Array.Fill(keyMaterial, (byte)19);
    string signingSecret = "whsec_" + Convert.ToBase64String(keyMaterial);

    BillingOptions billing = new()
    {
      Provider = BillingProviderNames.Stripe,
      Stripe = new StripeBillingOptions { WebhookSigningSecret = signingSecret }
    };

    TestMonitor<BillingOptions> monitor = new(billing);
    Mock<IBillingLedger> ledger = new();
    ledger
      .Setup(l => l.TryInsertWebhookEventAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(),
        It.IsAny<string>(), It.IsAny<CancellationToken>()))
      .ReturnsAsync(true);
    ledger
      .Setup(l => l.MarkWebhookProcessedAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
      .Returns(Task.CompletedTask);

    Mock<ITenantRepository> tenants = new();
    Mock<IAuditService> audit = new();
    BillingWebhookTrialActivator activator = new(ledger.Object, tenants.Object, audit.Object);
    Mock<IMarketplaceChangePlanWebhookMutationHandler> changePlan = new();
    StripeBillingSubscriptionWebhookProcessor subscriptionProcessor =
      new(ledger.Object, activator, changePlan.Object, audit.Object);

    Guid capturedCorrelation = Guid.Empty;
    Mock<ILlmTenantWalletStripeWebhookProcessor> walletProcessor = new();
    walletProcessor
      .Setup(p => p.ProcessPaymentIntentEventAsync(
        It.IsAny<string>(),
        It.IsAny<string>(),
        It.IsAny<string?>(),
        It.IsAny<long>(),
        It.IsAny<string?>(),
        It.IsAny<Guid>(),
        It.IsAny<CancellationToken>()))
      .Callback<string, string, string?, long, string?, Guid, CancellationToken>(
        (_, _, _, _, _, correlation, _) => capturedCorrelation = correlation)
      .Returns(Task.CompletedTask);

    Mock<ILlmTenantWalletRepository> walletRepository = new();
    walletRepository
      .Setup(r => r.TryInsertStripeWebhookIdempotencyAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
      .ReturnsAsync(true);

    Mock<IBillingWebhookReplayGuard> replayGuard = new();
    replayGuard
      .Setup(g => g.HasSeenAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
      .ReturnsAsync(false);
    replayGuard
      .Setup(g => g.RememberAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
      .Returns(Task.CompletedTask);

    StripeBillingProvider sut = new(
      monitor,
      ledger.Object,
      replayGuard.Object,
      subscriptionProcessor,
      walletProcessor.Object,
      walletRepository.Object,
      new StripeLinkedCustomerResolver(ledger.Object, monitor));

    Guid tenantId = Guid.Parse("bbbbbbbb-2222-3333-4444-555555555555");
    PaymentIntent intent = new()
    {
        Id = "pi_bad_correlation",
        Amount = 1500,
        AmountReceived = 1500,
        Metadata = new Dictionary<string, string>
        {
            { "purpose", "llm_wallet_refill" },
            { "tenant_id", tenantId.ToString("D") },
            { "correlation_id", "not-a-guid" },
        },
    };

    Event stripeEvent = new()
    {
        Id = "evt_wallet_bad_correlation",
        Type = "payment_intent.succeeded",
        ApiVersion = "2025-08-27.basil",
        Data = new EventData { Object = intent },
    };

    string json = stripeEvent.ToJson();
    string signature = BuildStripeV1Signature(signingSecret, json);

    BillingWebhookHandleResult result = await sut.HandleWebhookAsync(
      new BillingWebhookInbound
      {
        RawBody = json,
        StripeSignatureHeader = signature,
        StripeWebhookRoute = StripeBillingWebhookRoute.Wallet
      },
      CancellationToken.None);

    result.Succeeded.Should().BeTrue();
    capturedCorrelation.Should().NotBe(Guid.Empty);
  }

  [Fact]
  public async Task HandleWebhookAsync_wallet_retries_processor_when_prior_ledger_status_is_failed()
  {
    byte[] keyMaterial = new byte[32];
    Array.Fill(keyMaterial, (byte)18);
    string signingSecret = "whsec_" + Convert.ToBase64String(keyMaterial);

    BillingOptions billing = new()
    {
      Provider = BillingProviderNames.Stripe,
      Stripe = new StripeBillingOptions { WebhookSigningSecret = signingSecret }
    };

    TestMonitor<BillingOptions> monitor = new(billing);
    Mock<IBillingLedger> ledger = new();
    ledger
      .Setup(l => l.TryInsertWebhookEventAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(),
        It.IsAny<string>(), It.IsAny<CancellationToken>()))
      .ReturnsAsync(false);
    ledger
      .Setup(l => l.GetWebhookEventResultStatusAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
      .ReturnsAsync("Failed");
    ledger
      .Setup(l => l.MarkWebhookProcessedAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
      .Returns(Task.CompletedTask);

    Mock<ITenantRepository> tenants = new();
    Mock<IAuditService> audit = new();
    BillingWebhookTrialActivator activator = new(ledger.Object, tenants.Object, audit.Object);
    Mock<IMarketplaceChangePlanWebhookMutationHandler> changePlan = new();
    StripeBillingSubscriptionWebhookProcessor subscriptionProcessor =
      new(ledger.Object, activator, changePlan.Object, audit.Object);

    Mock<ILlmTenantWalletStripeWebhookProcessor> walletProcessor = new();
    Mock<ILlmTenantWalletRepository> walletRepository = new();
    walletRepository
      .Setup(r => r.TryInsertStripeWebhookIdempotencyAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
      .ReturnsAsync(true);

    Mock<IBillingWebhookReplayGuard> replayGuard = new();
    replayGuard
      .Setup(g => g.HasSeenAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
      .ReturnsAsync(false);
    replayGuard
      .Setup(g => g.RememberAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
      .Returns(Task.CompletedTask);

    StripeBillingProvider sut = new(
      monitor,
      ledger.Object,
      replayGuard.Object,
      subscriptionProcessor,
      walletProcessor.Object,
      walletRepository.Object,
      new StripeLinkedCustomerResolver(ledger.Object, monitor));

    Guid tenantId = Guid.Parse("bbbbbbbb-cccc-dddd-eeee-ffffffffffff");
    PaymentIntent intent = new()
    {
        Id = "pi_failed_ledger_retry",
        Amount = 2000,
        AmountReceived = 2000,
        Metadata = new Dictionary<string, string>
        {
            { "purpose", "llm_wallet_refill" },
            { "tenant_id", tenantId.ToString("D") },
        },
    };

    Event stripeEvent = new()
    {
        Id = "evt_wallet_failed_ledger_retry",
        Type = "payment_intent.succeeded",
        ApiVersion = "2025-08-27.basil",
        Data = new EventData { Object = intent },
    };

    string json = stripeEvent.ToJson();
    string signature = BuildStripeV1Signature(signingSecret, json);

    BillingWebhookHandleResult result = await sut.HandleWebhookAsync(
      new BillingWebhookInbound
      {
        RawBody = json,
        StripeSignatureHeader = signature,
        StripeWebhookRoute = StripeBillingWebhookRoute.Wallet
      },
      CancellationToken.None);

    result.IsReplayRejected.Should().BeFalse();
    result.Succeeded.Should().BeTrue();
    walletProcessor.Verify(
      p => p.ProcessPaymentIntentEventAsync(
        "payment_intent.succeeded",
        "pi_failed_ledger_retry",
        tenantId.ToString("D"),
        2000,
        It.IsAny<string?>(),
        It.IsAny<Guid>(),
        It.IsAny<CancellationToken>()),
      Times.Once);
  }

  [Fact]
  public async Task HandleWebhookAsync_wallet_payment_failed_inserts_idempotency_before_processor()
  {
    byte[] keyMaterial = new byte[32];
    Array.Fill(keyMaterial, (byte)17);
    string signingSecret = "whsec_" + Convert.ToBase64String(keyMaterial);

    BillingOptions billing = new()
    {
      Provider = BillingProviderNames.Stripe,
      Stripe = new StripeBillingOptions { WebhookSigningSecret = signingSecret }
    };

    TestMonitor<BillingOptions> monitor = new(billing);
    Mock<IBillingLedger> ledger = new();
    ledger
      .Setup(l => l.TryInsertWebhookEventAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(),
        It.IsAny<string>(), It.IsAny<CancellationToken>()))
      .ReturnsAsync(true);
    ledger
      .Setup(l => l.MarkWebhookProcessedAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
      .Returns(Task.CompletedTask);

    Mock<ITenantRepository> tenants = new();
    Mock<IAuditService> audit = new();
    BillingWebhookTrialActivator activator = new(ledger.Object, tenants.Object, audit.Object);
    Mock<IMarketplaceChangePlanWebhookMutationHandler> changePlan = new();
    StripeBillingSubscriptionWebhookProcessor subscriptionProcessor =
      new(ledger.Object, activator, changePlan.Object, audit.Object);

    Mock<ILlmTenantWalletStripeWebhookProcessor> walletProcessor = new();
    Mock<ILlmTenantWalletRepository> walletRepository = new();
    walletRepository
      .Setup(r => r.TryInsertStripeWebhookIdempotencyAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
      .ReturnsAsync(true);

    Mock<IBillingWebhookReplayGuard> replayGuard = new();
    replayGuard
      .Setup(g => g.HasSeenAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
      .ReturnsAsync(false);
    replayGuard
      .Setup(g => g.RememberAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
      .Returns(Task.CompletedTask);

    StripeBillingProvider sut = new(
      monitor,
      ledger.Object,
      replayGuard.Object,
      subscriptionProcessor,
      walletProcessor.Object,
      walletRepository.Object,
      new StripeLinkedCustomerResolver(ledger.Object, monitor));

    Guid tenantId = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");
    PaymentIntent intent = new()
    {
        Id = "pi_failed_wallet",
        Amount = 1000,
        Metadata = new Dictionary<string, string>
        {
            { "purpose", "llm_wallet_refill" },
            { "tenant_id", tenantId.ToString("D") },
        },
    };

    Event stripeEvent = new()
    {
        Id = "evt_wallet_payment_failed",
        Type = "payment_intent.payment_failed",
        ApiVersion = "2025-08-27.basil",
        Data = new EventData { Object = intent },
    };

    string json = stripeEvent.ToJson();
    string signature = BuildStripeV1Signature(signingSecret, json);

    BillingWebhookHandleResult result = await sut.HandleWebhookAsync(
      new BillingWebhookInbound
      {
        RawBody = json,
        StripeSignatureHeader = signature,
        StripeWebhookRoute = StripeBillingWebhookRoute.Wallet
      },
      CancellationToken.None);

    result.Succeeded.Should().BeTrue();
    walletRepository.Verify(
      r => r.TryInsertStripeWebhookIdempotencyAsync("evt_wallet_payment_failed", "payment_intent.payment_failed", It.IsAny<CancellationToken>()),
      Times.Once);
    walletProcessor.Verify(
      p => p.ProcessPaymentIntentEventAsync(
        "payment_intent.payment_failed",
        "pi_failed_wallet",
        tenantId.ToString("D"),
        1000L,
        null,
        It.IsAny<Guid>(),
        It.IsAny<CancellationToken>()),
      Times.Once);
  }

  [Fact]
  public async Task HandleWebhookAsync_wallet_passes_raw_padded_tenant_id_metadata_to_processor()
  {
    byte[] keyMaterial = new byte[32];
    Array.Fill(keyMaterial, (byte)18);
    string signingSecret = "whsec_" + Convert.ToBase64String(keyMaterial);

    BillingOptions billing = new()
    {
      Provider = BillingProviderNames.Stripe,
      Stripe = new StripeBillingOptions { WebhookSigningSecret = signingSecret }
    };

    TestMonitor<BillingOptions> monitor = new(billing);
    Mock<IBillingLedger> ledger = new();
    ledger
      .Setup(l => l.TryInsertWebhookEventAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(),
        It.IsAny<string>(), It.IsAny<CancellationToken>()))
      .ReturnsAsync(true);
    ledger
      .Setup(l => l.MarkWebhookProcessedAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
      .Returns(Task.CompletedTask);

    Mock<ITenantRepository> tenants = new();
    Mock<IAuditService> audit = new();
    BillingWebhookTrialActivator activator = new(ledger.Object, tenants.Object, audit.Object);
    Mock<IMarketplaceChangePlanWebhookMutationHandler> changePlan = new();
    StripeBillingSubscriptionWebhookProcessor subscriptionProcessor =
      new(ledger.Object, activator, changePlan.Object, audit.Object);

    Mock<ILlmTenantWalletStripeWebhookProcessor> walletProcessor = new();
    Mock<ILlmTenantWalletRepository> walletRepository = new();
    walletRepository
      .Setup(r => r.TryInsertStripeWebhookIdempotencyAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
      .ReturnsAsync(true);

    Mock<IBillingWebhookReplayGuard> replayGuard = new();
    replayGuard
      .Setup(g => g.HasSeenAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
      .ReturnsAsync(false);
    replayGuard
      .Setup(g => g.RememberAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
      .Returns(Task.CompletedTask);

    StripeBillingProvider sut = new(
      monitor,
      ledger.Object,
      replayGuard.Object,
      subscriptionProcessor,
      walletProcessor.Object,
      walletRepository.Object,
      new StripeLinkedCustomerResolver(ledger.Object, monitor));

    Guid tenantId = Guid.Parse("bbbbbbbb-cccc-dddd-eeee-ffffffffffff");
    string paddedTenantId = $" {tenantId:D} ";
    PaymentIntent intent = new()
    {
        Id = "pi_padded_tenant",
        Amount = 900,
        AmountReceived = 900,
        Metadata = new Dictionary<string, string>
        {
            { "purpose", "llm_wallet_refill" },
            { "tenant_id", paddedTenantId },
        },
    };

    Event stripeEvent = new()
    {
        Id = "evt_wallet_padded_tenant",
        Type = "payment_intent.succeeded",
        ApiVersion = "2025-08-27.basil",
        Data = new EventData { Object = intent },
    };

    string json = stripeEvent.ToJson();
    string signature = BuildStripeV1Signature(signingSecret, json);

    BillingWebhookHandleResult result = await sut.HandleWebhookAsync(
      new BillingWebhookInbound
      {
        RawBody = json,
        StripeSignatureHeader = signature,
        StripeWebhookRoute = StripeBillingWebhookRoute.Wallet
      },
      CancellationToken.None);

    result.Succeeded.Should().BeTrue();
    walletProcessor.Verify(
      p => p.ProcessPaymentIntentEventAsync(
        "payment_intent.succeeded",
        "pi_padded_tenant",
        paddedTenantId,
        900L,
        null,
        It.IsAny<Guid>(),
        It.IsAny<CancellationToken>()),
      Times.Once);
  }

  [Fact]
  public async Task HandleWebhookAsync_wallet_verifies_signature_with_wallet_specific_signing_secret()
  {
    byte[] walletKeyMaterial = new byte[32];
    Array.Fill(walletKeyMaterial, (byte)21);
    string walletSigningSecret = "whsec_" + Convert.ToBase64String(walletKeyMaterial);

    byte[] sharedKeyMaterial = new byte[32];
    Array.Fill(sharedKeyMaterial, (byte)22);
    string sharedSigningSecret = "whsec_" + Convert.ToBase64String(sharedKeyMaterial);

    BillingOptions billing = new()
    {
      Provider = BillingProviderNames.Stripe,
      Stripe = new StripeBillingOptions
      {
        WebhookSigningSecret = sharedSigningSecret,
        WalletWebhookSigningSecret = walletSigningSecret,
      }
    };

    TestMonitor<BillingOptions> monitor = new(billing);
    Mock<IBillingLedger> ledger = new();
    ledger
      .Setup(l => l.TryInsertWebhookEventAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(),
        It.IsAny<string>(), It.IsAny<CancellationToken>()))
      .ReturnsAsync(true);
    ledger
      .Setup(l => l.MarkWebhookProcessedAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
      .Returns(Task.CompletedTask);

    Mock<ITenantRepository> tenants = new();
    Mock<IAuditService> audit = new();
    BillingWebhookTrialActivator activator = new(ledger.Object, tenants.Object, audit.Object);
    Mock<IMarketplaceChangePlanWebhookMutationHandler> changePlan = new();
    StripeBillingSubscriptionWebhookProcessor subscriptionProcessor =
      new(ledger.Object, activator, changePlan.Object, audit.Object);

    Mock<ILlmTenantWalletStripeWebhookProcessor> walletProcessor = new();
    Mock<ILlmTenantWalletRepository> walletRepository = new();

    Mock<IBillingWebhookReplayGuard> replayGuard = new();
    replayGuard
      .Setup(g => g.HasSeenAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
      .ReturnsAsync(false);
    replayGuard
      .Setup(g => g.RememberAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
      .Returns(Task.CompletedTask);

    StripeBillingProvider sut = new(
      monitor,
      ledger.Object,
      replayGuard.Object,
      subscriptionProcessor,
      walletProcessor.Object,
      walletRepository.Object,
      new StripeLinkedCustomerResolver(ledger.Object, monitor));

    Event walletSignedEvent = new()
    {
        Id = "evt_wallet_dedicated_secret_ok",
        Type = "ping",
        ApiVersion = "2025-08-27.basil",
    };

    string walletJson = walletSignedEvent.ToJson();
    string walletSignature = BuildStripeV1Signature(walletSigningSecret, walletJson);

    BillingWebhookHandleResult walletSigned = await sut.HandleWebhookAsync(
      new BillingWebhookInbound
      {
        RawBody = walletJson,
        StripeSignatureHeader = walletSignature,
        StripeWebhookRoute = StripeBillingWebhookRoute.Wallet
      },
      CancellationToken.None);

    Event sharedSignedEvent = new()
    {
        Id = "evt_wallet_dedicated_secret_shared_fail",
        Type = "ping",
        ApiVersion = "2025-08-27.basil",
    };

    string sharedJson = sharedSignedEvent.ToJson();
    string sharedSignature = BuildStripeV1Signature(sharedSigningSecret, sharedJson);

    BillingWebhookHandleResult sharedSigned = await sut.HandleWebhookAsync(
      new BillingWebhookInbound
      {
        RawBody = sharedJson,
        StripeSignatureHeader = sharedSignature,
        StripeWebhookRoute = StripeBillingWebhookRoute.Wallet
      },
      CancellationToken.None);

    walletSigned.Succeeded.Should().BeTrue();
    sharedSigned.Succeeded.Should().BeFalse();
  }

  [Fact]
  public async Task HandleWebhookAsync_wallet_route_rejects_invoice_payment_failed_without_ledger_processed()
  {
    byte[] keyMaterial = new byte[32];
    Array.Fill(keyMaterial, (byte)20);
    string signingSecret = "whsec_" + Convert.ToBase64String(keyMaterial);

    BillingOptions billing = new()
    {
      Provider = BillingProviderNames.Stripe,
      Stripe = new StripeBillingOptions { WebhookSigningSecret = signingSecret }
    };

    TestMonitor<BillingOptions> monitor = new(billing);
    Mock<IBillingLedger> ledger = new();
    ledger
      .Setup(l => l.TryInsertWebhookEventAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(),
        It.IsAny<string>(), It.IsAny<CancellationToken>()))
      .ReturnsAsync(true);

    Mock<ITenantRepository> tenants = new();
    Mock<IAuditService> audit = new();
    BillingWebhookTrialActivator activator = new(ledger.Object, tenants.Object, audit.Object);
    Mock<IMarketplaceChangePlanWebhookMutationHandler> changePlan = new();
    StripeBillingSubscriptionWebhookProcessor subscriptionProcessor =
      new(ledger.Object, activator, changePlan.Object, audit.Object);

    Mock<ILlmTenantWalletStripeWebhookProcessor> walletProcessor = new();
    Mock<ILlmTenantWalletRepository> walletRepository = new();

    Mock<IBillingWebhookReplayGuard> replayGuard = new();
    replayGuard
      .Setup(g => g.HasSeenAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
      .ReturnsAsync(false);

    StripeBillingProvider sut = new(
      monitor,
      ledger.Object,
      replayGuard.Object,
      subscriptionProcessor,
      walletProcessor.Object,
      walletRepository.Object,
      new StripeLinkedCustomerResolver(ledger.Object, monitor));

    Event stripeEvent = new()
    {
        Id = "evt_wallet_invoice_failed",
        Type = "invoice.payment_failed",
        ApiVersion = "2025-08-27.basil",
        Data = new EventData { Object = new Invoice { Id = "in_test" } },
    };

    string json = stripeEvent.ToJson();
    string signature = BuildStripeV1Signature(signingSecret, json);

    BillingWebhookHandleResult result = await sut.HandleWebhookAsync(
      new BillingWebhookInbound
      {
        RawBody = json,
        StripeSignatureHeader = signature,
        StripeWebhookRoute = StripeBillingWebhookRoute.Wallet
      },
      CancellationToken.None);

    result.Succeeded.Should().BeFalse();
    walletProcessor.Verify(
      p => p.ProcessPaymentIntentEventAsync(
        It.IsAny<string>(),
        It.IsAny<string>(),
        It.IsAny<string?>(),
        It.IsAny<long>(),
        It.IsAny<string?>(),
        It.IsAny<Guid>(),
        It.IsAny<CancellationToken>()),
      Times.Never);
  }

  [Fact]
  public async Task HandleWebhookAsync_wallet_route_rejects_checkout_session_completed_without_ledger_processed()
  {
    byte[] keyMaterial = new byte[32];
    Array.Fill(keyMaterial, (byte)19);
    string signingSecret = "whsec_" + Convert.ToBase64String(keyMaterial);

    BillingOptions billing = new()
    {
      Provider = BillingProviderNames.Stripe,
      Stripe = new StripeBillingOptions { WebhookSigningSecret = signingSecret }
    };

    TestMonitor<BillingOptions> monitor = new(billing);
    Mock<IBillingLedger> ledger = new();
    ledger
      .Setup(l => l.TryInsertWebhookEventAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(),
        It.IsAny<string>(), It.IsAny<CancellationToken>()))
      .ReturnsAsync(true);

    Mock<ITenantRepository> tenants = new();
    Mock<IAuditService> audit = new();
    BillingWebhookTrialActivator activator = new(ledger.Object, tenants.Object, audit.Object);
    Mock<IMarketplaceChangePlanWebhookMutationHandler> changePlan = new();
    StripeBillingSubscriptionWebhookProcessor subscriptionProcessor =
      new(ledger.Object, activator, changePlan.Object, audit.Object);

    Mock<ILlmTenantWalletStripeWebhookProcessor> walletProcessor = new();
    Mock<ILlmTenantWalletRepository> walletRepository = new();

    Mock<IBillingWebhookReplayGuard> replayGuard = new();
    replayGuard
      .Setup(g => g.HasSeenAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
      .ReturnsAsync(false);

    StripeBillingProvider sut = new(
      monitor,
      ledger.Object,
      replayGuard.Object,
      subscriptionProcessor,
      walletProcessor.Object,
      walletRepository.Object,
      new StripeLinkedCustomerResolver(ledger.Object, monitor));

    Event stripeEvent = new()
    {
        Id = "evt_wallet_checkout_misroute",
        Type = "checkout.session.completed",
        ApiVersion = "2025-08-27.basil",
        Data = new EventData { Object = new Stripe.Checkout.Session { Id = "cs_test" } },
    };

    string json = stripeEvent.ToJson();
    string signature = BuildStripeV1Signature(signingSecret, json);

    BillingWebhookHandleResult result = await sut.HandleWebhookAsync(
      new BillingWebhookInbound
      {
        RawBody = json,
        StripeSignatureHeader = signature,
        StripeWebhookRoute = StripeBillingWebhookRoute.Wallet
      },
      CancellationToken.None);

    result.Succeeded.Should().BeFalse();
    ledger.Verify(
      l => l.MarkWebhookProcessedAsync(It.IsAny<string>(), "Processed", It.IsAny<CancellationToken>()),
      Times.Never);
    replayGuard.Verify(
      g => g.RememberAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
      Times.Never);
  }

  [Fact]
  public async Task HandleWebhookAsync_does_not_call_try_register_on_replay_guard()
  {
    byte[] keyMaterial = new byte[32];
    Array.Fill(keyMaterial, (byte)14);
    string signingSecret = "whsec_" + Convert.ToBase64String(keyMaterial);

    BillingOptions billing = new()
    {
      Provider = BillingProviderNames.Stripe,
      Stripe = new StripeBillingOptions { WebhookSigningSecret = signingSecret }
    };

    TestMonitor<BillingOptions> monitor = new(billing);
    Mock<IBillingLedger> ledger = new();
    ledger
      .Setup(l => l.TryInsertWebhookEventAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(),
        It.IsAny<string>(), It.IsAny<CancellationToken>()))
      .ReturnsAsync(true);

    Mock<ITenantRepository> tenants = new();
    Mock<IAuditService> audit = new();
    BillingWebhookTrialActivator activator = new(ledger.Object, tenants.Object, audit.Object);
    Mock<IMarketplaceChangePlanWebhookMutationHandler> changePlan = new();
    StripeBillingSubscriptionWebhookProcessor subscriptionProcessor =
      new(ledger.Object, activator, changePlan.Object, audit.Object);

    Mock<IBillingWebhookReplayGuard> replayGuard = new();
    replayGuard
      .Setup(g => g.HasSeenAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
      .ReturnsAsync(false);
    replayGuard
      .Setup(g => g.RememberAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
      .Returns(Task.CompletedTask);

    StripeBillingProvider sut = StripeBillingProviderTestSupport.CreateSut(
      monitor,
      ledger,
      subscriptionProcessor,
      changePlan,
      replayGuard);

    Event stripeEvent = new()
    {
        Id = "evt_no_try_register",
        Type = "ping",
        ApiVersion = "2025-08-27.basil",
    };

    string json = stripeEvent.ToJson();
    string signature = BuildStripeV1Signature(signingSecret, json);

    BillingWebhookHandleResult result = await sut.HandleWebhookAsync(
      new BillingWebhookInbound { RawBody = json, StripeSignatureHeader = signature },
      CancellationToken.None);

    result.Succeeded.Should().BeTrue();
    replayGuard.Verify(
      g => g.TryRegisterEventAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
      Times.Never);
    replayGuard.Verify(
      g => g.RememberAsync(BillingProviderNames.Stripe, "evt_no_try_register", It.IsAny<CancellationToken>()),
      Times.Once);
  }

  [Fact]
  public async Task HandleWebhookAsync_marks_ledger_processed_before_remember_on_success()
  {
    byte[] keyMaterial = new byte[32];
    Array.Fill(keyMaterial, (byte)23);
    string signingSecret = "whsec_" + Convert.ToBase64String(keyMaterial);

    BillingOptions billing = new()
    {
      Provider = BillingProviderNames.Stripe,
      Stripe = new StripeBillingOptions { WebhookSigningSecret = signingSecret }
    };

    TestMonitor<BillingOptions> monitor = new(billing);
    Mock<IBillingLedger> ledger = new();
    ledger
      .Setup(l => l.TryInsertWebhookEventAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(),
        It.IsAny<string>(), It.IsAny<CancellationToken>()))
      .ReturnsAsync(true);

    List<string> completionOrder = [];
    ledger
      .Setup(l => l.MarkWebhookProcessedAsync(It.IsAny<string>(), "Processed", It.IsAny<CancellationToken>()))
      .Callback(() => completionOrder.Add("mark"))
      .Returns(Task.CompletedTask);

    Mock<ITenantRepository> tenants = new();
    Mock<IAuditService> audit = new();
    BillingWebhookTrialActivator activator = new(ledger.Object, tenants.Object, audit.Object);
    Mock<IMarketplaceChangePlanWebhookMutationHandler> changePlan = new();
    StripeBillingSubscriptionWebhookProcessor subscriptionProcessor =
      new(ledger.Object, activator, changePlan.Object, audit.Object);

    Mock<IBillingWebhookReplayGuard> replayGuard = new();
    replayGuard
      .Setup(g => g.HasSeenAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
      .ReturnsAsync(false);
    replayGuard
      .Setup(g => g.RememberAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
      .Callback(() => completionOrder.Add("remember"))
      .Returns(Task.CompletedTask);

    StripeBillingProvider sut = StripeBillingProviderTestSupport.CreateSut(
      monitor,
      ledger,
      subscriptionProcessor,
      changePlan,
      replayGuard);

    Event stripeEvent = new()
    {
        Id = "evt_mark_before_remember",
        Type = "ping",
        ApiVersion = "2025-08-27.basil",
    };

    string json = stripeEvent.ToJson();
    string signature = BuildStripeV1Signature(signingSecret, json);

    BillingWebhookHandleResult result = await sut.HandleWebhookAsync(
      new BillingWebhookInbound { RawBody = json, StripeSignatureHeader = signature },
      CancellationToken.None);

    result.Succeeded.Should().BeTrue();
    completionOrder.Should().Equal("mark", "remember");
  }

  [Fact]
  public async Task HandleWebhookAsync_subscription_verifies_signature_with_subscription_specific_signing_secret()
  {
    byte[] subscriptionKeyMaterial = new byte[32];
    Array.Fill(subscriptionKeyMaterial, (byte)24);
    string subscriptionSigningSecret = "whsec_" + Convert.ToBase64String(subscriptionKeyMaterial);

    byte[] sharedKeyMaterial = new byte[32];
    Array.Fill(sharedKeyMaterial, (byte)25);
    string sharedSigningSecret = "whsec_" + Convert.ToBase64String(sharedKeyMaterial);

    BillingOptions billing = new()
    {
      Provider = BillingProviderNames.Stripe,
      Stripe = new StripeBillingOptions
      {
        WebhookSigningSecret = sharedSigningSecret,
        SubscriptionWebhookSigningSecret = subscriptionSigningSecret,
      }
    };

    TestMonitor<BillingOptions> monitor = new(billing);
    Mock<IBillingLedger> ledger = new();
    ledger
      .Setup(l => l.TryInsertWebhookEventAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(),
        It.IsAny<string>(), It.IsAny<CancellationToken>()))
      .ReturnsAsync(true);
    ledger
      .Setup(l => l.MarkWebhookProcessedAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
      .Returns(Task.CompletedTask);

    Mock<ITenantRepository> tenants = new();
    Mock<IAuditService> audit = new();
    BillingWebhookTrialActivator activator = new(ledger.Object, tenants.Object, audit.Object);
    Mock<IMarketplaceChangePlanWebhookMutationHandler> changePlan = new();
    StripeBillingSubscriptionWebhookProcessor subscriptionProcessor =
      new(ledger.Object, activator, changePlan.Object, audit.Object);

    Mock<IBillingWebhookReplayGuard> replayGuard = new();
    replayGuard
      .Setup(g => g.HasSeenAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
      .ReturnsAsync(false);
    replayGuard
      .Setup(g => g.RememberAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
      .Returns(Task.CompletedTask);

    StripeBillingProvider sut = StripeBillingProviderTestSupport.CreateSut(
      monitor,
      ledger,
      subscriptionProcessor,
      changePlan,
      replayGuard);

    Event subscriptionSignedEvent = new()
    {
        Id = "evt_subscription_dedicated_secret_ok",
        Type = "ping",
        ApiVersion = "2025-08-27.basil",
    };

    string subscriptionJson = subscriptionSignedEvent.ToJson();
    string subscriptionSignature = BuildStripeV1Signature(subscriptionSigningSecret, subscriptionJson);

    BillingWebhookHandleResult subscriptionSigned = await sut.HandleWebhookAsync(
      new BillingWebhookInbound
      {
        RawBody = subscriptionJson,
        StripeSignatureHeader = subscriptionSignature,
        StripeWebhookRoute = StripeBillingWebhookRoute.Subscription
      },
      CancellationToken.None);

    subscriptionSigned.Succeeded.Should().BeTrue();

    Event sharedOnlyEvent = new()
    {
        Id = "evt_subscription_shared_secret_rejected",
        Type = "ping",
        ApiVersion = "2025-08-27.basil",
    };

    string sharedJson = sharedOnlyEvent.ToJson();
    string sharedOnlySignature = BuildStripeV1Signature(sharedSigningSecret, sharedJson);

    BillingWebhookHandleResult sharedSigned = await sut.HandleWebhookAsync(
      new BillingWebhookInbound
      {
        RawBody = sharedJson,
        StripeSignatureHeader = sharedOnlySignature,
        StripeWebhookRoute = StripeBillingWebhookRoute.Subscription
      },
      CancellationToken.None);

    sharedSigned.Succeeded.Should().BeFalse();
  }

  private static string BuildStripeV1Signature(string whsecSecret, string payload)
  {
    byte[] key = Encoding.UTF8.GetBytes(whsecSecret);
    long timestamp = TimeProvider.System.GetUtcNow().ToUnixTimeSeconds();
    string signedPayload = $"{timestamp}.{payload}";

    using HMACSHA256 hmac = new(key);
    byte[] mac = hmac.ComputeHash(Encoding.UTF8.GetBytes(signedPayload));
    string hex = Convert.ToHexString(mac).ToLowerInvariant();

    return $"t={timestamp},v1={hex}";
  }

  private sealed class TestMonitor<T>(T value) : IOptionsMonitor<T>
    where T : class
  {
    public T CurrentValue => value;

    public T Get(string? name) => value;

    public IDisposable? OnChange(Action<T, string?> listener) => null;
  }
}

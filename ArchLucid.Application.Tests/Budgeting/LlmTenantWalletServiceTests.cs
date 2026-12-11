using ArchLucid.Core.Billing;
using ArchLucid.Application.Budgeting;
using ArchLucid.Application.Budgeting.Wallet;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Budgeting;
using ArchLucid.Core.Llm;
using ArchLucid.Persistence.Data.Repositories;

using FluentAssertions;

using Microsoft.Extensions.Logging.Abstractions;

using Moq;

namespace ArchLucid.Application.Tests.Budgeting;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class LlmTenantWalletServiceTests
{
    [SkippableFact]
    public async Task TryAuthorizeOverageSpendAsync_returns_false_when_balance_insufficient()
    {
        InMemoryLlmTenantWalletRepository repository = new();
        LlmTenantWalletService service = CreateService(repository);
        Guid tenantId = Guid.NewGuid();

        bool authorized = await service.TryAuthorizeOverageSpendAsync(tenantId, 25m, CancellationToken.None);

        authorized.Should().BeFalse();
    }

    [SkippableFact]
    public async Task TryAuthorizeOverageSpendAsync_returns_true_when_balance_covers_estimate()
    {
        InMemoryLlmTenantWalletRepository repository = new();
        Guid tenantId = Guid.NewGuid();

        await repository.TryCreditRefillAsync(tenantId, 50m, Guid.NewGuid(), null, int.Parse(TimeProvider.System.GetUtcNow().UtcDateTime.ToString("yyyyMM")), [], cancellationToken: CancellationToken.None);

        LlmTenantWalletService service = CreateService(repository);

        bool authorized = await service.TryAuthorizeOverageSpendAsync(tenantId, 25m, CancellationToken.None);

        authorized.Should().BeTrue();
        LlmTenantWalletView view = await service.GetWalletAsync(tenantId, CancellationToken.None);
        view.BalanceUsd.Should().Be(15m);
    }

    [SkippableFact]
    public async Task TryAuthorizeOverageSpendAsync_applies_overage_markup_so_estimate_near_balance_is_rejected()
    {
        InMemoryLlmTenantWalletRepository repository = new();
        Guid tenantId = Guid.NewGuid();

        await repository.TryCreditRefillAsync(tenantId, 50m, Guid.NewGuid(), null, int.Parse(TimeProvider.System.GetUtcNow().UtcDateTime.ToString("yyyyMM")), [], cancellationToken: CancellationToken.None);

        LlmTenantWalletService service = CreateService(repository);

        bool authorized = await service.TryAuthorizeOverageSpendAsync(tenantId, 40m, CancellationToken.None);

        authorized.Should().BeFalse();
        LlmTenantWalletView view = await service.GetWalletAsync(tenantId, CancellationToken.None);
        view.BalanceUsd.Should().Be(50m);
    }

    [SkippableFact]
    public async Task UpdateWalletAsync_rejects_invalid_monthly_cap_step()
    {
        LlmTenantWalletService service = CreateService(new InMemoryLlmTenantWalletRepository());
        Guid tenantId = Guid.NewGuid();

        LlmTenantWalletView? updated = await service.UpdateWalletAsync(
            tenantId,
            new LlmTenantWalletUpdateCommand { MonthlyCapUsd = 75m },
            CancellationToken.None);

        updated.Should().BeNull();
    }

    [SkippableFact]
    public async Task UpdateWalletAsync_rejects_enabling_auto_replenish_when_persisted_monthly_cap_is_invalid_step()
    {
        InMemoryLlmTenantWalletRepository repository = new();
        Guid tenantId = Guid.NewGuid();
        LlmTenantWalletService service = CreateService(repository);

        await repository.GetOrCreateAsync(tenantId, CancellationToken.None);
        LlmTenantWalletStateReadModel? seeded = await repository.UpdateSettingsAsync(
            new LlmTenantWalletUpdateSettingsRequest
            {
                TenantId = tenantId,
                MonthlyCapUsd = 75m,
                StripeCustomerId = "cus_test",
                StripePaymentMethodId = "pm_test",
            },
            CancellationToken.None);

        seeded.Should().NotBeNull();

        LlmTenantWalletView? updated = await service.UpdateWalletAsync(
            tenantId,
            new LlmTenantWalletUpdateCommand
            {
                AutoReplenishEnabled = true,
                ExpectedRowVersion = seeded!.RowVersion,
            },
            CancellationToken.None);

        updated.Should().BeNull("enabling auto-replenish must re-validate persisted monthly cap step size");
    }

    [SkippableFact]
    public async Task UpdateWalletAsync_rejects_enabling_auto_replenish_when_persisted_monthly_cap_is_zero()
    {
        InMemoryLlmTenantWalletRepository repository = new();
        Guid tenantId = Guid.NewGuid();
        LlmTenantWalletService service = CreateService(repository);

        await repository.GetOrCreateAsync(tenantId, CancellationToken.None);
        LlmTenantWalletStateReadModel? seeded = await repository.UpdateSettingsAsync(
            new LlmTenantWalletUpdateSettingsRequest
            {
                TenantId = tenantId,
                MonthlyCapUsd = 0m,
                StripeCustomerId = "cus_test",
                StripePaymentMethodId = "pm_test",
            },
            CancellationToken.None);

        seeded.Should().NotBeNull();

        LlmTenantWalletView? updated = await service.UpdateWalletAsync(
            tenantId,
            new LlmTenantWalletUpdateCommand
            {
                AutoReplenishEnabled = true,
                ExpectedRowVersion = seeded!.RowVersion,
            },
            CancellationToken.None);

        updated.Should().BeNull("zero monthly cap cannot satisfy auto-replenish enable validation");
    }

    [SkippableFact]
    public async Task UpdateWalletAsync_rejects_enabling_auto_replenish_when_explicit_monthly_cap_is_zero_in_same_put()
    {
        InMemoryLlmTenantWalletRepository repository = new();
        Guid tenantId = Guid.NewGuid();
        LlmTenantWalletService service = CreateService(repository);

        await repository.GetOrCreateAsync(tenantId, CancellationToken.None);
        LlmTenantWalletStateReadModel? seeded = await repository.UpdateSettingsAsync(
            new LlmTenantWalletUpdateSettingsRequest
            {
                TenantId = tenantId,
                MonthlyCapUsd = 100m,
                StripeCustomerId = "cus_test",
                StripePaymentMethodId = "pm_test",
            },
            CancellationToken.None);

        seeded.Should().NotBeNull();

        LlmTenantWalletView? updated = await service.UpdateWalletAsync(
            tenantId,
            new LlmTenantWalletUpdateCommand
            {
                AutoReplenishEnabled = true,
                MonthlyCapUsd = 0m,
                ExpectedRowVersion = seeded!.RowVersion,
            },
            CancellationToken.None);

        updated.Should().BeNull("explicit zero cap in enable PUT must fail before persist");
    }

    [SkippableFact]
    public async Task UpdateWalletAsync_rejects_enabling_auto_replenish_with_zero_cap_on_fresh_wallet_without_prior_settings()
    {
        InMemoryLlmTenantWalletRepository repository = new();
        Guid tenantId = Guid.NewGuid();
        LlmTenantWalletService service = CreateService(repository);

        LlmTenantWalletView? updated = await service.UpdateWalletAsync(
            tenantId,
            new LlmTenantWalletUpdateCommand
            {
                AutoReplenishEnabled = true,
                MonthlyCapUsd = 0m,
                StripeCustomerId = "cus_test",
                StripePaymentMethodId = "pm_test",
            },
            CancellationToken.None);

        updated.Should().BeNull(
            "service cap-only guard does not apply on fresh wallet, but consume-stage enable pre-check must still reject zero cap");
    }

    [SkippableFact]
    public async Task UpdateWalletAsync_enabling_with_payment_method_uses_linked_customer_instead_of_stale_persisted_customer()
    {
        InMemoryLlmTenantWalletRepository repository = new();
        Guid tenantId = Guid.NewGuid();

        await repository.GetOrCreateAsync(tenantId, CancellationToken.None);
        LlmTenantWalletStateReadModel? seeded = await repository.UpdateSettingsAsync(
            new LlmTenantWalletUpdateSettingsRequest
            {
                TenantId = tenantId,
                MonthlyCapUsd = 100m,
                StripeCustomerId = "cus_stale_persisted",
                StripePaymentMethodId = "pm_old",
            },
            CancellationToken.None);

        seeded.Should().NotBeNull();

        Mock<IStripeLinkedCustomerResolver> linkedCustomer = new();
        linkedCustomer
            .Setup(r => r.TryResolveLinkedCustomerIdAsync(tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync("cus_linked");

        Mock<IStripeWalletPaymentIdentifierGuard> guard = new();
        guard
            .Setup(g => g.AllowsWalletUpdateAsync(
                tenantId,
                null,
                "pm_new",
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        guard
            .Setup(g => g.AllowsWalletUpdateAsync(
                tenantId,
                "cus_stale_persisted",
                "pm_new",
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        guard
            .Setup(g => g.AllowsWalletUpdateAsync(
                tenantId,
                "cus_linked",
                "pm_new",
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        LlmTenantWalletService service = CreateService(
            repository,
            new Mock<IStripeWalletGateway>().Object,
            stripePaymentIdentifierGuard: guard.Object,
            stripeLinkedCustomerResolver: linkedCustomer.Object);

        LlmTenantWalletView? updated = await service.UpdateWalletAsync(
            tenantId,
            new LlmTenantWalletUpdateCommand
            {
                AutoReplenishEnabled = true,
                StripePaymentMethodId = "pm_new",
                ExpectedRowVersion = seeded!.RowVersion,
            },
            CancellationToken.None);

        updated.Should().NotBeNull();
        updated!.AutoReplenishEnabled.Should().BeTrue();

        LlmTenantWalletStateReadModel state = await repository.GetOrCreateAsync(tenantId, CancellationToken.None);
        state.StripeCustomerId.Should().Be("cus_linked");
        state.StripePaymentMethodId.Should().Be("pm_new");
    }

    [SkippableFact]
    public async Task UpdateWalletAsync_rejects_put_when_payment_method_fails_guard_even_if_customer_matches_linked()
    {
        InMemoryLlmTenantWalletRepository repository = new();
        Guid tenantId = Guid.NewGuid();
        LlmTenantWalletService service = CreateService(repository);

        await repository.GetOrCreateAsync(tenantId, CancellationToken.None);

        Mock<IStripeLinkedCustomerResolver> linkedCustomer = new();
        linkedCustomer
            .Setup(r => r.TryResolveLinkedCustomerIdAsync(tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync("cus_linked");

        Mock<IStripeWalletPaymentIdentifierGuard> guard = new();
        guard
            .Setup(g => g.AllowsWalletUpdateAsync(
                tenantId,
                "cus_linked",
                "pm_not_attached",
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        service = CreateService(
            repository,
            new Mock<IStripeWalletGateway>().Object,
            stripePaymentIdentifierGuard: guard.Object,
            stripeLinkedCustomerResolver: linkedCustomer.Object);

        LlmTenantWalletView? updated = await service.UpdateWalletAsync(
            tenantId,
            new LlmTenantWalletUpdateCommand
            {
                StripeCustomerId = "cus_linked",
                StripePaymentMethodId = "pm_not_attached",
            },
            CancellationToken.None);

        updated.Should().BeNull();
    }

    [SkippableFact]
    public async Task UpdateWalletAsync_treats_null_stripe_customer_like_omitted_for_partial_put()
    {
        InMemoryLlmTenantWalletRepository repository = new();
        Guid tenantId = Guid.NewGuid();
        LlmTenantWalletService service = CreateService(repository);

        await repository.GetOrCreateAsync(tenantId, CancellationToken.None);
        LlmTenantWalletStateReadModel? seeded = await repository.UpdateSettingsAsync(
            new LlmTenantWalletUpdateSettingsRequest
            {
                TenantId = tenantId,
                MonthlyCapUsd = 50m,
                StripeCustomerId = "cus_keep",
                StripePaymentMethodId = "pm_keep",
            },
            CancellationToken.None);

        seeded.Should().NotBeNull();

        LlmTenantWalletView? updatedWithNull = await service.UpdateWalletAsync(
            tenantId,
            new LlmTenantWalletUpdateCommand
            {
                MonthlyCapUsd = 100m,
                StripeCustomerId = null,
                StripePaymentMethodId = null,
                ExpectedRowVersion = seeded!.RowVersion,
            },
            CancellationToken.None);

        updatedWithNull.Should().NotBeNull();
        updatedWithNull!.MonthlyCapUsd.Should().Be(100m);

        LlmTenantWalletStateReadModel afterNull = await repository.GetOrCreateAsync(tenantId, CancellationToken.None);
        afterNull.StripeCustomerId.Should().Be("cus_keep");
        afterNull.StripePaymentMethodId.Should().Be("pm_keep");
    }

    [SkippableFact]
    public async Task UpdateWalletAsync_treats_whitespace_payment_method_id_like_omitted_for_partial_put()
    {
        InMemoryLlmTenantWalletRepository repository = new();
        Guid tenantId = Guid.NewGuid();

        await repository.GetOrCreateAsync(tenantId, CancellationToken.None);
        LlmTenantWalletStateReadModel? seeded = await repository.UpdateSettingsAsync(
            new LlmTenantWalletUpdateSettingsRequest
            {
                TenantId = tenantId,
                StripeCustomerId = "cus_keep",
                StripePaymentMethodId = "pm_keep",
            },
            CancellationToken.None);

        seeded.Should().NotBeNull();

        Mock<IStripeWalletPaymentIdentifierGuard> guard = new();
        guard
            .Setup(g => g.AllowsWalletUpdateAsync(
                tenantId,
                null,
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        LlmTenantWalletService service = CreateService(
            repository,
            new Mock<IStripeWalletGateway>().Object,
            stripePaymentIdentifierGuard: guard.Object);

        LlmTenantWalletView? updated = await service.UpdateWalletAsync(
            tenantId,
            new LlmTenantWalletUpdateCommand
            {
                StripePaymentMethodId = "   ",
                ExpectedRowVersion = seeded!.RowVersion,
            },
            CancellationToken.None);

        updated.Should().NotBeNull();
        guard.Verify(
            g => g.AllowsWalletUpdateAsync(tenantId, null, null, It.IsAny<CancellationToken>()),
            Times.Once);

        LlmTenantWalletStateReadModel state = await repository.GetOrCreateAsync(tenantId, CancellationToken.None);
        state.StripePaymentMethodId.Should().Be("pm_keep");
    }

    [SkippableFact]
    public async Task UpdateWalletAsync_persists_linked_stripe_customer_when_put_updates_payment_method_only()
    {
        InMemoryLlmTenantWalletRepository repository = new();
        Guid tenantId = Guid.NewGuid();

        await repository.GetOrCreateAsync(tenantId, CancellationToken.None);
        LlmTenantWalletStateReadModel? seeded = await repository.UpdateSettingsAsync(
            new LlmTenantWalletUpdateSettingsRequest
            {
                TenantId = tenantId,
                StripeCustomerId = "cus_stale_pre_guard",
                StripePaymentMethodId = "pm_old",
            },
            CancellationToken.None);

        seeded.Should().NotBeNull();

        Mock<IStripeLinkedCustomerResolver> linkedCustomer = new();
        linkedCustomer
            .Setup(r => r.TryResolveLinkedCustomerIdAsync(tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync("cus_linked");

        Mock<IStripeWalletPaymentIdentifierGuard> guard = new();
        guard
            .Setup(g => g.AllowsWalletUpdateAsync(
                tenantId,
                null,
                "pm_new",
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        guard
            .Setup(g => g.AllowsWalletUpdateAsync(
                tenantId,
                "cus_linked",
                "pm_new",
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        guard
            .Setup(g => g.AllowsWalletUpdateAsync(
                tenantId,
                "cus_stale_pre_guard",
                "pm_new",
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        LlmTenantWalletService service = CreateService(
            repository,
            new Mock<IStripeWalletGateway>().Object,
            stripePaymentIdentifierGuard: guard.Object,
            stripeLinkedCustomerResolver: linkedCustomer.Object);

        LlmTenantWalletView? updated = await service.UpdateWalletAsync(
            tenantId,
            new LlmTenantWalletUpdateCommand
            {
                StripePaymentMethodId = "pm_new",
                ExpectedRowVersion = seeded!.RowVersion,
            },
            CancellationToken.None);

        updated.Should().NotBeNull();

        LlmTenantWalletStateReadModel state = await repository.GetOrCreateAsync(tenantId, CancellationToken.None);
        state.StripeCustomerId.Should().Be("cus_linked");
        state.StripePaymentMethodId.Should().Be("pm_new");
    }

    [SkippableFact]
    public async Task UpdateWalletAsync_rejects_stripe_customer_id_that_guard_blocks()
    {
        InMemoryLlmTenantWalletRepository repository = new();
        Guid tenantId = Guid.NewGuid();

        Mock<IStripeWalletPaymentIdentifierGuard> guard = new();
        guard
            .Setup(g => g.AllowsWalletUpdateAsync(
                tenantId,
                "cus_other_tenant",
                "pm_victim",
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        LlmTenantWalletService service = CreateService(repository, new Mock<IStripeWalletGateway>().Object, stripePaymentIdentifierGuard: guard.Object);

        LlmTenantWalletView? updated = await service.UpdateWalletAsync(
            tenantId,
            new LlmTenantWalletUpdateCommand
            {
                StripeCustomerId = "cus_other_tenant",
                StripePaymentMethodId = "pm_victim",
            },
            CancellationToken.None);

        updated.Should().BeNull();
    }

    [SkippableFact]
    public async Task UpdateWalletAsync_preserves_stripe_customer_when_put_sends_empty_string_customer_id()
    {
        InMemoryLlmTenantWalletRepository repository = new();
        Guid tenantId = Guid.NewGuid();
        LlmTenantWalletService service = CreateService(repository);

        await repository.GetOrCreateAsync(tenantId, CancellationToken.None);
        LlmTenantWalletStateReadModel? seeded = await repository.UpdateSettingsAsync(
            new LlmTenantWalletUpdateSettingsRequest
            {
                TenantId = tenantId,
                StripeCustomerId = "cus_test",
                StripePaymentMethodId = "pm_test",
            },
            CancellationToken.None);

        seeded.Should().NotBeNull();

        LlmTenantWalletView? updated = await service.UpdateWalletAsync(
            tenantId,
            new LlmTenantWalletUpdateCommand
            {
                AutoReplenishEnabled = true,
                MonthlyCapUsd = 100m,
                StripeCustomerId = string.Empty,
                ExpectedRowVersion = seeded!.RowVersion,
            },
            CancellationToken.None);

        updated.Should().NotBeNull();
        updated!.HasPaymentMethod.Should().BeTrue();

        LlmTenantWalletStateReadModel state = await repository.GetOrCreateAsync(tenantId, CancellationToken.None);
        state.StripeCustomerId.Should().Be("cus_test");
        state.StripePaymentMethodId.Should().Be("pm_test");
    }

    [SkippableFact]
    public async Task UpdateWalletAsync_rejects_enabling_auto_replenish_when_persisted_stripe_identifiers_fail_guard()
    {
        InMemoryLlmTenantWalletRepository repository = new();
        Guid tenantId = Guid.NewGuid();

        await repository.GetOrCreateAsync(tenantId, CancellationToken.None);
        LlmTenantWalletStateReadModel? seeded = await repository.UpdateSettingsAsync(
            new LlmTenantWalletUpdateSettingsRequest
            {
                TenantId = tenantId,
                MonthlyCapUsd = 100m,
                StripeCustomerId = "cus_legacy_foreign",
                StripePaymentMethodId = "pm_legacy_foreign",
            },
            CancellationToken.None);

        seeded.Should().NotBeNull();

        Mock<IStripeWalletPaymentIdentifierGuard> guard = new();
        guard
            .Setup(g => g.AllowsWalletUpdateAsync(
                tenantId,
                null,
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        guard
            .Setup(g => g.AllowsWalletUpdateAsync(
                tenantId,
                "cus_legacy_foreign",
                "pm_legacy_foreign",
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        LlmTenantWalletService service = CreateService(
            repository,
            new Mock<IStripeWalletGateway>().Object,
            stripePaymentIdentifierGuard: guard.Object);

        LlmTenantWalletView? updated = await service.UpdateWalletAsync(
            tenantId,
            new LlmTenantWalletUpdateCommand
            {
                AutoReplenishEnabled = true,
                ExpectedRowVersion = seeded!.RowVersion,
            },
            CancellationToken.None);

        updated.Should().BeNull();
    }

    [SkippableFact]
    public async Task UpdateWalletAsync_rejects_enabling_auto_replenish_when_no_payment_method_is_persisted()
    {
        InMemoryLlmTenantWalletRepository repository = new();
        Guid tenantId = Guid.NewGuid();
        LlmTenantWalletService service = CreateService(repository);

        await repository.GetOrCreateAsync(tenantId, CancellationToken.None);
        LlmTenantWalletStateReadModel? seeded = await repository.UpdateSettingsAsync(
            new LlmTenantWalletUpdateSettingsRequest
            {
                TenantId = tenantId,
                MonthlyCapUsd = 100m,
            },
            CancellationToken.None);

        seeded.Should().NotBeNull();

        LlmTenantWalletView? updated = await service.UpdateWalletAsync(
            tenantId,
            new LlmTenantWalletUpdateCommand
            {
                AutoReplenishEnabled = true,
                ExpectedRowVersion = seeded!.RowVersion,
            },
            CancellationToken.None);

        updated.Should().BeNull();
    }

    [SkippableFact]
    public async Task UpdateWalletAsync_rejects_enabling_auto_replenish_with_stripe_customer_but_no_payment_method_in_same_request()
    {
        InMemoryLlmTenantWalletRepository repository = new();
        Guid tenantId = Guid.NewGuid();

        await repository.GetOrCreateAsync(tenantId, CancellationToken.None);
        LlmTenantWalletStateReadModel? seeded = await repository.UpdateSettingsAsync(
            new LlmTenantWalletUpdateSettingsRequest
            {
                TenantId = tenantId,
                MonthlyCapUsd = 100m,
            },
            CancellationToken.None);

        seeded.Should().NotBeNull();

        Mock<IStripeLinkedCustomerResolver> linkedCustomer = new();
        linkedCustomer
            .Setup(r => r.TryResolveLinkedCustomerIdAsync(tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync("cus_linked");

        Mock<IStripeWalletPaymentIdentifierGuard> guard = new();
        guard
            .Setup(g => g.AllowsWalletUpdateAsync(
                tenantId,
                "cus_linked",
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        LlmTenantWalletService service = CreateService(
            repository,
            new Mock<IStripeWalletGateway>().Object,
            stripePaymentIdentifierGuard: guard.Object,
            stripeLinkedCustomerResolver: linkedCustomer.Object);

        LlmTenantWalletView? updated = await service.UpdateWalletAsync(
            tenantId,
            new LlmTenantWalletUpdateCommand
            {
                AutoReplenishEnabled = true,
                StripeCustomerId = "cus_linked",
                ExpectedRowVersion = seeded!.RowVersion,
            },
            CancellationToken.None);

        updated.Should().BeNull(
            "enabling auto-replenish in one PUT must require a charge-ready payment method, not customer id alone");
    }

    [SkippableFact]
    public async Task UpdateWalletAsync_rejects_enabling_auto_replenish_with_payment_method_only_when_linked_customer_unresolved()
    {
        InMemoryLlmTenantWalletRepository repository = new();
        Guid tenantId = Guid.NewGuid();

        await repository.GetOrCreateAsync(tenantId, CancellationToken.None);
        LlmTenantWalletStateReadModel? seeded = await repository.UpdateSettingsAsync(
            new LlmTenantWalletUpdateSettingsRequest
            {
                TenantId = tenantId,
                MonthlyCapUsd = 100m,
            },
            CancellationToken.None);

        seeded.Should().NotBeNull();

        Mock<IStripeLinkedCustomerResolver> linkedCustomer = new();
        linkedCustomer
            .Setup(r => r.TryResolveLinkedCustomerIdAsync(tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((string?)null);

        Mock<IStripeWalletPaymentIdentifierGuard> guard = new();
        guard
            .Setup(g => g.AllowsWalletUpdateAsync(
                tenantId,
                null,
                "pm_new",
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        LlmTenantWalletService service = CreateService(
            repository,
            new Mock<IStripeWalletGateway>().Object,
            stripePaymentIdentifierGuard: guard.Object,
            stripeLinkedCustomerResolver: linkedCustomer.Object);

        LlmTenantWalletView? updated = await service.UpdateWalletAsync(
            tenantId,
            new LlmTenantWalletUpdateCommand
            {
                AutoReplenishEnabled = true,
                StripePaymentMethodId = "pm_new",
                ExpectedRowVersion = seeded!.RowVersion,
            },
            CancellationToken.None);

        updated.Should().BeNull(
            "enable with payment method only requires a resolved or persisted customer before auto-replenish can turn on");
    }

    [SkippableFact]
    public async Task UpdateWalletAsync_rejects_enabling_auto_replenish_when_whitespace_stripe_customer_id_normalizes_to_null()
    {
        InMemoryLlmTenantWalletRepository repository = new();
        Guid tenantId = Guid.NewGuid();
        LlmTenantWalletService service = CreateService(repository);

        await repository.GetOrCreateAsync(tenantId, CancellationToken.None);
        LlmTenantWalletStateReadModel? seeded = await repository.UpdateSettingsAsync(
            new LlmTenantWalletUpdateSettingsRequest
            {
                TenantId = tenantId,
                MonthlyCapUsd = 100m,
            },
            CancellationToken.None);

        seeded.Should().NotBeNull();

        LlmTenantWalletView? updated = await service.UpdateWalletAsync(
            tenantId,
            new LlmTenantWalletUpdateCommand
            {
                AutoReplenishEnabled = true,
                StripeCustomerId = "   ",
                ExpectedRowVersion = seeded!.RowVersion,
            },
            CancellationToken.None);

        updated.Should().BeNull(
            "whitespace Stripe customer ids normalize to omitted values and cannot satisfy enable validation alone");
    }

    [SkippableFact]
    public async Task UpdateWalletAsync_preserves_stripe_identifiers_when_disabling_auto_replenish_without_stripe_fields()
    {
        InMemoryLlmTenantWalletRepository repository = new();
        Guid tenantId = Guid.NewGuid();
        LlmTenantWalletService service = CreateService(repository);

        await repository.GetOrCreateAsync(tenantId, CancellationToken.None);
        LlmTenantWalletStateReadModel? seeded = await repository.UpdateSettingsAsync(
            new LlmTenantWalletUpdateSettingsRequest
            {
                TenantId = tenantId,
                AutoReplenishEnabled = true,
                MonthlyCapUsd = 100m,
                StripeCustomerId = "cus_keep",
                StripePaymentMethodId = "pm_keep",
            },
            CancellationToken.None);

        seeded.Should().NotBeNull();

        LlmTenantWalletView? updated = await service.UpdateWalletAsync(
            tenantId,
            new LlmTenantWalletUpdateCommand
            {
                AutoReplenishEnabled = false,
                ExpectedRowVersion = seeded!.RowVersion,
            },
            CancellationToken.None);

        updated.Should().NotBeNull();
        updated!.AutoReplenishEnabled.Should().BeFalse();
        updated.MonthlyCapUsd.Should().Be(100m);

        LlmTenantWalletStateReadModel state = await repository.GetOrCreateAsync(tenantId, CancellationToken.None);
        state.StripeCustomerId.Should().Be("cus_keep");
        state.StripePaymentMethodId.Should().Be("pm_keep");
    }

    [SkippableFact]
    public async Task UpdateWalletAsync_allows_enabling_auto_replenish_when_monthly_cap_already_persisted()
    {
        InMemoryLlmTenantWalletRepository repository = new();
        Guid tenantId = Guid.NewGuid();
        LlmTenantWalletService service = CreateService(repository);

        await repository.GetOrCreateAsync(tenantId, CancellationToken.None);
        LlmTenantWalletStateReadModel? seeded = await repository.UpdateSettingsAsync(
            new LlmTenantWalletUpdateSettingsRequest
            {
                TenantId = tenantId,
                MonthlyCapUsd = 100m,
                StripeCustomerId = "cus_test",
                StripePaymentMethodId = "pm_test",
            },
            CancellationToken.None);

        seeded.Should().NotBeNull();
        byte[] rowVersion = seeded!.RowVersion;

        LlmTenantWalletView? updated = await service.UpdateWalletAsync(
            tenantId,
            new LlmTenantWalletUpdateCommand
            {
                AutoReplenishEnabled = true,
                ExpectedRowVersion = rowVersion,
            },
            CancellationToken.None);

        updated.Should().NotBeNull("partial wallet PUT must not require resubmitting an already-valid monthly cap");
        updated!.AutoReplenishEnabled.Should().BeTrue();
        updated.MonthlyCapUsd.Should().Be(100m);
    }

    [SkippableFact]
    public async Task UpdateWalletAsync_allows_monthly_cap_only_put_while_auto_replenish_remains_enabled()
    {
        InMemoryLlmTenantWalletRepository repository = new();
        Guid tenantId = Guid.NewGuid();
        LlmTenantWalletService service = CreateService(repository);

        await repository.GetOrCreateAsync(tenantId, CancellationToken.None);
        LlmTenantWalletStateReadModel? enabled = await repository.UpdateSettingsAsync(
            new LlmTenantWalletUpdateSettingsRequest
            {
                TenantId = tenantId,
                AutoReplenishEnabled = true,
                MonthlyCapUsd = 100m,
                StripeCustomerId = "cus_test",
                StripePaymentMethodId = "pm_test",
            },
            CancellationToken.None);

        enabled.Should().NotBeNull();
        byte[] rowVersion = enabled!.RowVersion;

        LlmTenantWalletView? updated = await service.UpdateWalletAsync(
            tenantId,
            new LlmTenantWalletUpdateCommand
            {
                MonthlyCapUsd = 150m,
                ExpectedRowVersion = rowVersion,
            },
            CancellationToken.None);

        updated.Should().NotBeNull(
            "cap-only PUT while auto-replenish stays enabled must not require re-enabling or resubmitting Stripe ids");
        updated!.AutoReplenishEnabled.Should().BeTrue();
        updated.MonthlyCapUsd.Should().Be(150m);
    }

    [SkippableFact]
    public async Task UpdateWalletAsync_materializes_wallet_row_without_prior_get()
    {
        InMemoryLlmTenantWalletRepository repository = new();
        Guid tenantId = Guid.NewGuid();
        LlmTenantWalletService service = CreateService(repository);

        LlmTenantWalletView? updated = await service.UpdateWalletAsync(
            tenantId,
            new LlmTenantWalletUpdateCommand
            {
                AutoReplenishEnabled = false,
                MonthlyCapUsd = 100m,
            },
            CancellationToken.None);

        updated.Should().NotBeNull(
            "first wallet settings PUT must not require a prior GET when the tenant row is not materialized yet");
        updated!.MonthlyCapUsd.Should().Be(100m);
    }

    [SkippableFact]
    public async Task UpdateWalletAsync_allows_monthly_cap_at_catalog_max_step_boundary()
    {
        InMemoryLlmTenantWalletRepository repository = new();
        Guid tenantId = Guid.NewGuid();
        LlmTenantWalletService service = CreateService(repository);

        await repository.GetOrCreateAsync(tenantId, CancellationToken.None);

        LlmTenantWalletView? updated = await service.UpdateWalletAsync(
            tenantId,
            new LlmTenantWalletUpdateCommand
            {
                MonthlyCapUsd = LlmTenantWalletDefaults.MaxMonthlyAutoReplenishCapUsd,
            },
            CancellationToken.None);

        updated.Should().NotBeNull();
        updated!.MonthlyCapUsd.Should().Be(LlmTenantWalletDefaults.MaxMonthlyAutoReplenishCapUsd);
    }

    [SkippableFact]
    public async Task UpdateWalletAsync_rejects_cap_only_zero_while_auto_replenish_remains_enabled()
    {
        InMemoryLlmTenantWalletRepository repository = new();
        Guid tenantId = Guid.NewGuid();
        LlmTenantWalletService service = CreateService(repository);

        await repository.GetOrCreateAsync(tenantId, CancellationToken.None);
        LlmTenantWalletStateReadModel? enabled = await repository.UpdateSettingsAsync(
            new LlmTenantWalletUpdateSettingsRequest
            {
                TenantId = tenantId,
                AutoReplenishEnabled = true,
                MonthlyCapUsd = 100m,
                StripeCustomerId = "cus_test",
                StripePaymentMethodId = "pm_test",
            },
            CancellationToken.None);

        enabled.Should().NotBeNull();

        LlmTenantWalletView? updated = await service.UpdateWalletAsync(
            tenantId,
            new LlmTenantWalletUpdateCommand
            {
                MonthlyCapUsd = 0m,
                ExpectedRowVersion = enabled!.RowVersion,
            },
            CancellationToken.None);

        updated.Should().BeNull(
            "cap-only zero PUT must not persist while auto-replenish stays enabled");
    }

    [SkippableFact]
    public async Task UpdateWalletAsync_allows_disabling_auto_replenish_with_zero_cap_in_same_put()
    {
        InMemoryLlmTenantWalletRepository repository = new();
        Guid tenantId = Guid.NewGuid();
        LlmTenantWalletService service = CreateService(repository);

        await repository.GetOrCreateAsync(tenantId, CancellationToken.None);
        LlmTenantWalletStateReadModel? enabled = await repository.UpdateSettingsAsync(
            new LlmTenantWalletUpdateSettingsRequest
            {
                TenantId = tenantId,
                AutoReplenishEnabled = true,
                MonthlyCapUsd = 100m,
                StripeCustomerId = "cus_test",
                StripePaymentMethodId = "pm_test",
            },
            CancellationToken.None);

        enabled.Should().NotBeNull();

        LlmTenantWalletView? updated = await service.UpdateWalletAsync(
            tenantId,
            new LlmTenantWalletUpdateCommand
            {
                AutoReplenishEnabled = false,
                MonthlyCapUsd = 0m,
                ExpectedRowVersion = enabled!.RowVersion,
            },
            CancellationToken.None);

        updated.Should().NotBeNull(
            "disabling auto-replenish in the same PUT must remain allowed when monthly cap is zero");
        updated!.AutoReplenishEnabled.Should().BeFalse();
        updated.MonthlyCapUsd.Should().Be(0m);
    }

    [SkippableFact]
    public async Task UpdateWalletAsync_rejects_monthly_cap_above_catalog_max()
    {
        InMemoryLlmTenantWalletRepository repository = new();
        Guid tenantId = Guid.NewGuid();
        LlmTenantWalletService service = CreateService(repository);

        await repository.GetOrCreateAsync(tenantId, CancellationToken.None);

        LlmTenantWalletView? updated = await service.UpdateWalletAsync(
            tenantId,
            new LlmTenantWalletUpdateCommand
            {
                MonthlyCapUsd = LlmTenantWalletDefaults.MaxMonthlyAutoReplenishCapUsd + 50m,
            },
            CancellationToken.None);

        updated.Should().BeNull();
    }

    [SkippableFact]
    public async Task TryAutoRefillAsync_returns_false_when_monthly_cap_would_be_exceeded()
    {
        InMemoryLlmTenantWalletRepository repository = new();
        Guid tenantId = Guid.NewGuid();

        await repository.GetOrCreateAsync(tenantId, CancellationToken.None);
        await repository.UpdateSettingsAsync(
            new LlmTenantWalletUpdateSettingsRequest
            {
                TenantId = tenantId,
                AutoReplenishEnabled = true,
                MonthlyCapUsd = 50m,
                StripeCustomerId = "cus_test",
                StripePaymentMethodId = "pm_test",
            },
            CancellationToken.None);

        await repository.TryCreditRefillAsync(tenantId, 50m, Guid.NewGuid(), null, int.Parse(TimeProvider.System.GetUtcNow().UtcDateTime.ToString("yyyyMM")), [], cancellationToken: CancellationToken.None);

        Mock<IStripeWalletGateway> stripe = new();
        stripe
            .Setup(s => s.ChargeRefillAsync(
                It.IsAny<Guid>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<decimal>(),
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(StripeWalletChargeResult.Ok("pi_test"));

        LlmTenantWalletService service = CreateService(repository, stripe.Object);

        bool refilled = await service.TryAutoRefillAsync(tenantId, Guid.NewGuid(), CancellationToken.None);

        refilled.Should().BeFalse();
        stripe.Verify(
            s => s.ChargeRefillAsync(
                It.IsAny<Guid>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<decimal>(),
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [SkippableFact]
    public async Task TryAutoRefillAsync_passes_trimmed_stripe_identifiers_to_charge_when_persisted_values_have_padding()
    {
        InMemoryLlmTenantWalletRepository repository = new();
        Guid tenantId = Guid.NewGuid();

        await repository.GetOrCreateAsync(tenantId, CancellationToken.None);
        await repository.UpdateSettingsAsync(
            new LlmTenantWalletUpdateSettingsRequest
            {
                TenantId = tenantId,
                AutoReplenishEnabled = true,
                MonthlyCapUsd = 100m,
                StripeCustomerId = "  cus_test  ",
                StripePaymentMethodId = "  pm_test  ",
            },
            CancellationToken.None);

        await repository.TryCreditRefillAsync(
            tenantId,
            0m,
            Guid.NewGuid(),
            null,
            int.Parse(TimeProvider.System.GetUtcNow().UtcDateTime.ToString("yyyyMM")),
            [],
            cancellationToken: CancellationToken.None);

        Mock<IStripeWalletGateway> stripe = new();
        stripe
            .Setup(s => s.ChargeRefillAsync(
                tenantId,
                "cus_test",
                "pm_test",
                It.IsAny<decimal>(),
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(StripeWalletChargeResult.Ok("pi_trimmed_ids"));

        LlmTenantWalletService service = CreateService(repository, stripe.Object);

        bool refilled = await service.TryAutoRefillAsync(tenantId, Guid.NewGuid(), CancellationToken.None);

        refilled.Should().BeTrue();
        stripe.Verify(
            s => s.ChargeRefillAsync(
                tenantId,
                "cus_test",
                "pm_test",
                It.IsAny<decimal>(),
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [SkippableFact]
    public async Task TryAutoRefillAsync_skips_stripe_charge_when_persisted_identifiers_fail_guard()
    {
        InMemoryLlmTenantWalletRepository repository = new();
        Guid tenantId = Guid.NewGuid();

        await repository.GetOrCreateAsync(tenantId, CancellationToken.None);
        await repository.UpdateSettingsAsync(
            new LlmTenantWalletUpdateSettingsRequest
            {
                TenantId = tenantId,
                AutoReplenishEnabled = true,
                MonthlyCapUsd = 100m,
                StripeCustomerId = "cus_legacy_foreign",
                StripePaymentMethodId = "pm_legacy_foreign",
            },
            CancellationToken.None);

        await repository.TryCreditRefillAsync(tenantId, 0m, Guid.NewGuid(), null, int.Parse(TimeProvider.System.GetUtcNow().UtcDateTime.ToString("yyyyMM")), [], cancellationToken: CancellationToken.None);

        Mock<IStripeWalletPaymentIdentifierGuard> guard = new();
        guard
            .Setup(g => g.AllowsWalletUpdateAsync(
                tenantId,
                "cus_legacy_foreign",
                "pm_legacy_foreign",
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        Mock<IStripeWalletGateway> stripe = new();

        LlmTenantWalletService service = CreateService(repository, stripe.Object, stripePaymentIdentifierGuard: guard.Object);

        bool refilled = await service.TryAutoRefillAsync(tenantId, Guid.NewGuid(), CancellationToken.None);

        refilled.Should().BeFalse();
        stripe.Verify(
            s => s.ChargeRefillAsync(
                It.IsAny<Guid>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<decimal>(),
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        LlmTenantWalletStateReadModel state = await repository.GetOrCreateAsync(tenantId, CancellationToken.None);
        state.AutoReplenishEnabled.Should().BeTrue(
            "guard refusal skips charge but does not silently disable auto-replenish; operator fixes identifiers or disables explicitly");
    }

    [SkippableFact]
    public async Task TryAutoRefillAsync_credits_wallet_when_stripe_succeeds()
    {
        InMemoryLlmTenantWalletRepository repository = new();
        Guid tenantId = Guid.NewGuid();

        await repository.GetOrCreateAsync(tenantId, CancellationToken.None);
        await repository.UpdateSettingsAsync(
            new LlmTenantWalletUpdateSettingsRequest
            {
                TenantId = tenantId,
                AutoReplenishEnabled = true,
                MonthlyCapUsd = 100m,
                StripeCustomerId = "cus_test",
                StripePaymentMethodId = "pm_test",
            },
            CancellationToken.None);

        await repository.TryCreditRefillAsync(tenantId, 0m, Guid.NewGuid(), null, int.Parse(TimeProvider.System.GetUtcNow().UtcDateTime.ToString("yyyyMM")), [], cancellationToken: CancellationToken.None);

        Mock<IStripeWalletGateway> stripe = new();
        stripe
            .Setup(s => s.ChargeRefillAsync(
                It.IsAny<Guid>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<decimal>(),
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(StripeWalletChargeResult.Ok("pi_test_1"));

        LlmTenantWalletService service = CreateService(repository, stripe.Object);

        bool refilled = await service.TryAutoRefillAsync(tenantId, Guid.NewGuid(), CancellationToken.None);

        refilled.Should().BeTrue();
        LlmTenantWalletView view = await service.GetWalletAsync(tenantId, CancellationToken.None);
        view.BalanceUsd.Should().Be(50m);
        view.AutoRefillsThisUtcMonthCount.Should().Be(1);
    }

    [SkippableFact]
    public async Task ApplyWebhookPaymentIntentSucceededAsync_updates_last_refill_utc_on_stripe_topup()
    {
        InMemoryLlmTenantWalletRepository repository = new();
        Guid tenantId = Guid.NewGuid();
        LlmTenantWalletService service = CreateService(repository);

        DateTimeOffset before = TimeProvider.System.GetUtcNow();

        bool credited = await service.ApplyWebhookPaymentIntentSucceededAsync(
            tenantId,
            "pi_updates_last_refill",
            25m,
            Guid.NewGuid(),
            CancellationToken.None);

        credited.Should().BeTrue();
        LlmTenantWalletView view = await service.GetWalletAsync(tenantId, CancellationToken.None);
        view.LastRefillUtc.Should().NotBeNull("Stripe payment-intent credits must stamp LastRefillUtc for billing UI");
        view.LastRefillUtc!.Value.Should().BeOnOrAfter(before).And.BeOnOrBefore(TimeProvider.System.GetUtcNow());
    }

    [SkippableFact]
    public async Task TryAutoRefillAsync_succeeds_after_small_webhook_topup_without_counting_toward_monthly_cap()
    {
        InMemoryLlmTenantWalletRepository repository = new();
        Guid tenantId = Guid.NewGuid();

        await repository.GetOrCreateAsync(tenantId, CancellationToken.None);
        await repository.UpdateSettingsAsync(
            new LlmTenantWalletUpdateSettingsRequest
            {
                TenantId = tenantId,
                AutoReplenishEnabled = true,
                MonthlyCapUsd = 50m,
                StripeCustomerId = "cus_test",
                StripePaymentMethodId = "pm_test",
            },
            CancellationToken.None);

        LlmTenantWalletService service = CreateService(repository, new Mock<IStripeWalletGateway>().Object);

        bool webhookCredited = await service.ApplyWebhookPaymentIntentSucceededAsync(
            tenantId,
            "pi_small_topup_blocks_cap",
            5m,
            Guid.NewGuid(),
            CancellationToken.None);

        webhookCredited.Should().BeTrue();
        (await service.GetWalletAsync(tenantId, CancellationToken.None)).AutoRefillsThisUtcMonthCount.Should().Be(0,
            "operator webhook top-ups must not consume the auto-replenish monthly refill count");

        Mock<IStripeWalletGateway> stripe = new();
        stripe
            .Setup(s => s.ChargeRefillAsync(
                It.IsAny<Guid>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<decimal>(),
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(StripeWalletChargeResult.Ok("pi_auto_after_webhook"));

        service = CreateService(repository, stripe.Object);

        bool refilled = await service.TryAutoRefillAsync(tenantId, Guid.NewGuid(), CancellationToken.None);

        refilled.Should().BeTrue("a $5 webhook top-up must not exhaust the $50 monthly auto-replenish cap");
        (await service.GetWalletAsync(tenantId, CancellationToken.None)).BalanceUsd.Should().Be(55m);
        (await service.GetWalletAsync(tenantId, CancellationToken.None)).AutoRefillsThisUtcMonthCount.Should().Be(1);
    }

    [SkippableFact]
    public async Task ApplyWebhookPaymentIntentSucceededAsync_enqueues_auto_refill_when_credit_leaves_balance_below_trigger_threshold()
    {
        InMemoryLlmTenantWalletRepository repository = new();
        Guid tenantId = Guid.NewGuid();

        await repository.GetOrCreateAsync(tenantId, CancellationToken.None);
        await repository.UpdateSettingsAsync(
            new LlmTenantWalletUpdateSettingsRequest
            {
                TenantId = tenantId,
                AutoReplenishEnabled = true,
                MonthlyCapUsd = 100m,
                StripeCustomerId = "cus_test",
                StripePaymentMethodId = "pm_test",
            },
            CancellationToken.None);

        LlmWalletSettlementQueue queue = new();
        LlmTenantWalletService service = CreateService(repository, new Mock<IStripeWalletGateway>().Object, queue: queue);

        bool credited = await service.ApplyWebhookPaymentIntentSucceededAsync(
            tenantId,
            "pi_small_topup",
            5m,
            Guid.NewGuid(),
            CancellationToken.None);

        credited.Should().BeTrue();
        LlmTenantWalletView view = await service.GetWalletAsync(tenantId, CancellationToken.None);
        view.BalanceUsd.Should().Be(5m);
        view.BalanceUsd.Should().BeLessThan(LlmTenantWalletDefaults.RefillTriggerThresholdUsd);

        queue.Reader.TryRead(out LlmWalletSettlementWorkItem item).Should().BeTrue(
            "Stripe payment-intent webhook credit must enqueue auto-refill when balance remains below the trigger threshold");
        item.Kind.Should().Be(LlmWalletSettlementKind.AutoRefill);
        item.TenantId.Should().Be(tenantId);
    }

    [SkippableFact]
    public async Task ApplyWebhookPaymentIntentSucceededAsync_is_idempotent_for_same_payment_intent()
    {
        InMemoryLlmTenantWalletRepository repository = new();
        Guid tenantId = Guid.NewGuid();
        Guid correlationId = Guid.NewGuid();
        LlmTenantWalletService service = CreateService(repository);

        bool first = await service.ApplyWebhookPaymentIntentSucceededAsync(
            tenantId,
            "pi_dup",
            50m,
            correlationId,
            CancellationToken.None);

        bool second = await service.ApplyWebhookPaymentIntentSucceededAsync(
            tenantId,
            "pi_dup",
            50m,
            Guid.NewGuid(),
            CancellationToken.None);

        first.Should().BeTrue();
        second.Should().BeTrue();

        LlmTenantWalletView view = await service.GetWalletAsync(tenantId, CancellationToken.None);
        view.BalanceUsd.Should().Be(50m);
    }

    [SkippableFact]
    public async Task GetWalletAsync_returns_zero_auto_refill_count_after_utc_month_rollover_when_prior_month_at_cap()
    {
        InMemoryLlmTenantWalletRepository repository = new();
        Guid tenantId = Guid.NewGuid();
        DateTimeOffset augustUtc = new(2026, 8, 15, 0, 0, 0, TimeSpan.Zero);
        FakeTimeProvider timeProvider = new(augustUtc);
        int julyYearMonth = 202607;

        await repository.GetOrCreateAsync(tenantId, CancellationToken.None);
        await repository.UpdateSettingsAsync(
            new LlmTenantWalletUpdateSettingsRequest
            {
                TenantId = tenantId,
                AutoReplenishEnabled = true,
                MonthlyCapUsd = 100m,
                StripeCustomerId = "cus_test",
                StripePaymentMethodId = "pm_test",
            },
            CancellationToken.None);

        await repository.TryCreditRefillAsync(tenantId, 50m, Guid.NewGuid(), "pi_july_1", julyYearMonth, [], cancellationToken: CancellationToken.None);
        await repository.TryCreditRefillAsync(tenantId, 50m, Guid.NewGuid(), "pi_july_2", julyYearMonth, [], cancellationToken: CancellationToken.None);

        LlmTenantWalletService service = CreateService(repository, new Mock<IStripeWalletGateway>().Object, timeProvider: timeProvider);

        LlmTenantWalletView view = await service.GetWalletAsync(tenantId, CancellationToken.None);

        view.AutoRefillsThisUtcMonthCount.Should().Be(0, "wallet read must not surface prior-month refill counts after UTC month rollover");
    }

    [SkippableFact]
    public async Task TryAutoRefillAsync_allows_refill_after_utc_month_rollover_when_prior_month_at_cap()
    {
        InMemoryLlmTenantWalletRepository repository = new();
        Guid tenantId = Guid.NewGuid();
        DateTimeOffset augustUtc = new(2026, 8, 15, 0, 0, 0, TimeSpan.Zero);
        FakeTimeProvider timeProvider = new(augustUtc);
        int julyYearMonth = 202607;

        await repository.GetOrCreateAsync(tenantId, CancellationToken.None);
        await repository.UpdateSettingsAsync(
            new LlmTenantWalletUpdateSettingsRequest
            {
                TenantId = tenantId,
                AutoReplenishEnabled = true,
                MonthlyCapUsd = 100m,
                StripeCustomerId = "cus_test",
                StripePaymentMethodId = "pm_test",
            },
            CancellationToken.None);

        await repository.TryCreditRefillAsync(tenantId, 50m, Guid.NewGuid(), "pi_july_1", julyYearMonth, [], cancellationToken: CancellationToken.None);
        await repository.TryCreditRefillAsync(tenantId, 50m, Guid.NewGuid(), "pi_july_2", julyYearMonth, [], cancellationToken: CancellationToken.None);
        await repository.TryConsumeAsync(tenantId, 95m, Guid.NewGuid(), [], cancellationToken: CancellationToken.None);

        Mock<IStripeWalletGateway> stripe = new();
        stripe
            .Setup(s => s.ChargeRefillAsync(
                It.IsAny<Guid>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<decimal>(),
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(StripeWalletChargeResult.Ok("pi_august_1"));

        LlmTenantWalletService service = CreateService(repository, stripe.Object, timeProvider: timeProvider);

        bool refilled = await service.TryAutoRefillAsync(tenantId, Guid.NewGuid(), CancellationToken.None);

        refilled.Should().BeTrue();
        LlmTenantWalletView view = await service.GetWalletAsync(tenantId, CancellationToken.None);
        view.BalanceUsd.Should().Be(55m);
        view.AutoRefillsThisUtcMonthCount.Should().Be(1);
    }

    [SkippableFact]
    public async Task TryAutoRefillAsync_parallel_requests_charge_stripe_only_once_when_balance_below_trigger()
    {
        InMemoryLlmTenantWalletRepository repository = new();
        Guid tenantId = Guid.NewGuid();

        await repository.GetOrCreateAsync(tenantId, CancellationToken.None);
        await repository.UpdateSettingsAsync(
            new LlmTenantWalletUpdateSettingsRequest
            {
                TenantId = tenantId,
                AutoReplenishEnabled = true,
                MonthlyCapUsd = 100m,
                StripeCustomerId = "cus_test",
                StripePaymentMethodId = "pm_test",
            },
            CancellationToken.None);

        await repository.TryCreditRefillAsync(
            tenantId,
            5m,
            Guid.NewGuid(),
            null,
            int.Parse(TimeProvider.System.GetUtcNow().UtcDateTime.ToString("yyyyMM")),
            [],
            cancellationToken: CancellationToken.None);

        int chargeCalls = 0;
        int paymentIntentCounter = 0;
        using SemaphoreSlim chargeStarted = new(0, 2);
        using SemaphoreSlim allowChargeComplete = new(0, 2);

        Mock<IStripeWalletGateway> stripe = new();
        stripe
            .Setup(s => s.ChargeRefillAsync(
                It.IsAny<Guid>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<decimal>(),
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()))
            .Returns(async () =>
            {
                Interlocked.Increment(ref chargeCalls);
                chargeStarted.Release();
                await allowChargeComplete.WaitAsync();

                return StripeWalletChargeResult.Ok($"pi_{Interlocked.Increment(ref paymentIntentCounter)}");
            });

        LlmTenantWalletService service = CreateService(repository, stripe.Object);

        Task<bool> first = service.TryAutoRefillAsync(tenantId, Guid.NewGuid(), CancellationToken.None);
        Task<bool> second = service.TryAutoRefillAsync(tenantId, Guid.NewGuid(), CancellationToken.None);

        (await chargeStarted.WaitAsync(TimeSpan.FromSeconds(5))).Should().BeTrue();
        chargeCalls.Should().Be(1, "concurrent auto-refill must not double-charge Stripe while the first refill is in flight");

        allowChargeComplete.Release();

        bool[] results = await Task.WhenAll(first, second);

        results.Count(static succeeded => succeeded).Should().Be(1);
        (await service.GetWalletAsync(tenantId, CancellationToken.None)).BalanceUsd.Should().Be(55m);
    }

    [SkippableFact]
    public async Task TryAutoRefillAsync_retries_wallet_credit_without_second_stripe_charge_when_first_credit_fails()
    {
        InMemoryLlmTenantWalletRepository inner = new();
        Guid tenantId = Guid.NewGuid();

        await inner.GetOrCreateAsync(tenantId, CancellationToken.None);
        await inner.UpdateSettingsAsync(
            new LlmTenantWalletUpdateSettingsRequest
            {
                TenantId = tenantId,
                AutoReplenishEnabled = true,
                MonthlyCapUsd = 100m,
                StripeCustomerId = "cus_test",
                StripePaymentMethodId = "pm_test",
            },
            CancellationToken.None);

        await inner.TryCreditRefillAsync(
            tenantId,
            5m,
            Guid.NewGuid(),
            null,
            int.Parse(TimeProvider.System.GetUtcNow().UtcDateTime.ToString("yyyyMM")),
            [],
            cancellationToken: CancellationToken.None);

        int creditAttempts = 0;
        Mock<ILlmTenantWalletRepository> repository = new();
        repository
            .Setup(r => r.GetOrCreateAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .Returns((Guid id, CancellationToken ct) => inner.GetOrCreateAsync(id, ct));
        repository
            .Setup(r => r.UpdateSettingsAsync(It.IsAny<LlmTenantWalletUpdateSettingsRequest>(), It.IsAny<CancellationToken>()))
            .Returns((LlmTenantWalletUpdateSettingsRequest request, CancellationToken ct) => inner.UpdateSettingsAsync(request, ct));
        repository
            .Setup(r => r.TryCreditRefillAsync(
                It.IsAny<Guid>(),
                It.IsAny<decimal>(),
                It.IsAny<Guid>(),
                It.IsAny<string?>(),
                It.IsAny<int>(),
                It.IsAny<byte[]>(),
                It.IsAny<bool>(),
                It.IsAny<CancellationToken>()))
            .Returns((
                Guid id,
                decimal amountUsd,
                Guid correlationId,
                string? stripePaymentIntentId,
                int utcYearMonth,
                byte[] expectedRowVersion,
                bool incrementMonthlyAutoRefillCount,
                CancellationToken ct) =>
            {
                creditAttempts++;

                if (creditAttempts <= LlmTenantWalletConsumeRetry.MaxOptimisticRetries)
                    return Task.FromResult(LlmTenantWalletCreditResult.Conflict());

                return inner.TryCreditRefillAsync(
                    id,
                    amountUsd,
                    correlationId,
                    stripePaymentIntentId,
                    utcYearMonth,
                    expectedRowVersion,
                    incrementMonthlyAutoRefillCount,
                    ct);
            });
        repository
            .Setup(r => r.TryConsumeAsync(It.IsAny<Guid>(), It.IsAny<decimal>(), It.IsAny<Guid>(), It.IsAny<byte[]>(), It.IsAny<CancellationToken>()))
            .Returns((Guid id, decimal amountUsd, Guid correlationId, byte[] expectedRowVersion, CancellationToken ct) =>
                inner.TryConsumeAsync(id, amountUsd, correlationId, expectedRowVersion, ct));
        repository
            .Setup(r => r.TryCreditAdjustmentAsync(It.IsAny<Guid>(), It.IsAny<decimal>(), It.IsAny<Guid>(), It.IsAny<byte[]>(), It.IsAny<CancellationToken>()))
            .Returns((Guid id, decimal amountUsd, Guid correlationId, byte[] expectedRowVersion, CancellationToken ct) =>
                inner.TryCreditAdjustmentAsync(id, amountUsd, correlationId, expectedRowVersion, ct));
        repository
            .Setup(r => r.TryInsertStripeWebhookIdempotencyAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns((string stripeEventId, string eventType, CancellationToken ct) =>
                inner.TryInsertStripeWebhookIdempotencyAsync(stripeEventId, eventType, ct));
        repository
            .Setup(r => r.LedgerContainsPaymentIntentAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns((string stripePaymentIntentId, CancellationToken ct) =>
                inner.LedgerContainsPaymentIntentAsync(stripePaymentIntentId, ct));

        int chargeCalls = 0;
        Mock<IStripeWalletGateway> stripe = new();
        stripe
            .Setup(s => s.ChargeRefillAsync(
                It.IsAny<Guid>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<decimal>(),
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()))
            .Returns(() =>
            {
                Interlocked.Increment(ref chargeCalls);

                return Task.FromResult(StripeWalletChargeResult.Ok("pi_pending_credit"));
            });

        LlmWalletSettlementQueue queue = new();
        LlmTenantWalletService service = CreateService(repository.Object, stripe.Object, queue);

        bool first = await service.TryAutoRefillAsync(tenantId, Guid.NewGuid(), CancellationToken.None);
        first.Should().BeFalse();
        chargeCalls.Should().Be(1);

        queue.Reader.TryRead(out LlmWalletSettlementWorkItem queued).Should().BeTrue();
        queued.Kind.Should().Be(LlmWalletSettlementKind.ConfirmedRefillCredit);
        queued.StripePaymentIntentId.Should().Be("pi_pending_credit");

        bool second = await service.TryAutoRefillAsync(tenantId, Guid.NewGuid(), CancellationToken.None);
        second.Should().BeTrue();
        chargeCalls.Should().Be(1);
        (await service.GetWalletAsync(tenantId, CancellationToken.None)).BalanceUsd.Should().Be(55m);
    }

    [SkippableFact]
    public async Task TryAutoRefillAsync_settles_pending_credit_without_re_running_payment_identifier_guard()
    {
        InMemoryLlmTenantWalletRepository repository = new();
        Guid tenantId = Guid.NewGuid();

        await repository.GetOrCreateAsync(tenantId, CancellationToken.None);
        await repository.UpdateSettingsAsync(
            new LlmTenantWalletUpdateSettingsRequest
            {
                TenantId = tenantId,
                AutoReplenishEnabled = true,
                MonthlyCapUsd = 100m,
                StripeCustomerId = "cus_test",
                StripePaymentMethodId = "pm_test",
            },
            CancellationToken.None);

        await repository.TryCreditRefillAsync(
            tenantId,
            5m,
            Guid.NewGuid(),
            null,
            int.Parse(TimeProvider.System.GetUtcNow().UtcDateTime.ToString("yyyyMM")),
            [],
            cancellationToken: CancellationToken.None);

        Mock<IStripeWalletPaymentIdentifierGuard> guard = new();
        guard
            .Setup(g => g.AllowsWalletUpdateAsync(
                It.IsAny<Guid>(),
                It.IsAny<string?>(),
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        Mock<IStripeWalletGateway> stripe = new();
        stripe
            .Setup(s => s.ChargeRefillAsync(
                It.IsAny<Guid>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<decimal>(),
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(StripeWalletChargeResult.AwaitingCompletion("pi_pending_guard_once", "processing"));
        stripe.Setup(s => s.GetRefillPaymentAsync(tenantId, "pi_pending_guard_once", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new StripeWalletRefillPayment(StripeWalletRefillPaymentStatus.Succeeded, 50m));

        LlmTenantWalletService service = CreateService(
            repository,
            stripe.Object,
            stripePaymentIdentifierGuard: guard.Object);

        bool first = await service.TryAutoRefillAsync(tenantId, Guid.NewGuid(), CancellationToken.None);
        first.Should().BeFalse();

        bool second = await service.TryAutoRefillAsync(tenantId, Guid.NewGuid(), CancellationToken.None);
        second.Should().BeTrue();

        guard.Verify(
            g => g.AllowsWalletUpdateAsync(
                tenantId,
                "cus_test",
                "pm_test",
                It.IsAny<CancellationToken>()),
            Times.Once,
            "pending settlement credits an already-authorized payment intent without a second guard pass");
    }

    [SkippableFact]
    public async Task TryAutoRefillAsync_defers_credit_without_second_charge_when_stripe_returns_processing_payment_intent()
    {
        InMemoryLlmTenantWalletRepository repository = new();
        Guid tenantId = Guid.NewGuid();

        await repository.GetOrCreateAsync(tenantId, CancellationToken.None);
        await repository.UpdateSettingsAsync(
            new LlmTenantWalletUpdateSettingsRequest
            {
                TenantId = tenantId,
                AutoReplenishEnabled = true,
                MonthlyCapUsd = 100m,
                StripeCustomerId = "cus_test",
                StripePaymentMethodId = "pm_test",
            },
            CancellationToken.None);

        await repository.TryCreditRefillAsync(
            tenantId,
            5m,
            Guid.NewGuid(),
            null,
            int.Parse(TimeProvider.System.GetUtcNow().UtcDateTime.ToString("yyyyMM")),
            [],
            cancellationToken: CancellationToken.None);

        int chargeCalls = 0;
        Mock<IStripeWalletGateway> stripe = new();
        stripe
            .Setup(s => s.ChargeRefillAsync(
                It.IsAny<Guid>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<decimal>(),
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()))
            .Returns(() =>
            {
                Interlocked.Increment(ref chargeCalls);

                return Task.FromResult(StripeWalletChargeResult.AwaitingCompletion("pi_processing", "processing"));
            });
        stripe.Setup(s => s.GetRefillPaymentAsync(tenantId, "pi_processing", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new StripeWalletRefillPayment(StripeWalletRefillPaymentStatus.Pending));

        Mock<IAuditService> audit = new();
        audit.Setup(a => a.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        LlmWalletSettlementQueue queue = new();
        LlmTenantWalletService service = CreateService(repository, stripe.Object, queue, auditService: audit.Object);

        bool first = await service.TryAutoRefillAsync(tenantId, Guid.NewGuid(), CancellationToken.None);
        first.Should().BeFalse();
        chargeCalls.Should().Be(1);

        queue.Reader.TryRead(out _).Should().BeFalse("an unsettled payment must not be queued for credit");
        (await service.TryAutoRefillAsync(tenantId, Guid.NewGuid(), CancellationToken.None)).Should().BeFalse();
        (await service.GetWalletAsync(tenantId, CancellationToken.None)).BalanceUsd.Should().Be(5m);

        audit.Verify(
            a => a.LogAsync(
                It.Is<AuditEvent>(e => e.EventType == AuditEventTypes.LlmWalletRefillFailed),
                It.IsAny<CancellationToken>()),
            Times.Never);

        bool webhookCredited = await service.ApplyWebhookPaymentIntentSucceededAsync(
            tenantId,
            "pi_processing",
            50m,
            Guid.NewGuid(),
            CancellationToken.None);

        webhookCredited.Should().BeTrue();

        (await service.ApplyWebhookPaymentIntentSucceededAsync(
            tenantId, "pi_processing", 50m, Guid.NewGuid())).Should().BeTrue("the same confirmed payment is idempotent");

        bool second = await service.TryAutoRefillAsync(tenantId, Guid.NewGuid(), CancellationToken.None);
        second.Should().BeFalse("the confirmed webhook already settled the refill");
        chargeCalls.Should().Be(1);
        LlmTenantWalletView wallet = await service.GetWalletAsync(tenantId, CancellationToken.None);
        wallet.BalanceUsd.Should().Be(55m);
        wallet.AutoRefillsThisUtcMonthCount.Should().Be(2, "one seeded refill and one confirmed automatic refill");
    }

    [Theory]
    [InlineData(StripeWalletRefillPaymentStatus.Pending)]
    [InlineData(StripeWalletRefillPaymentStatus.Unverified)]
    public async Task TryAutoRefillAsync_reconciles_same_intent_when_webhook_is_delayed(StripeWalletRefillPaymentStatus firstRead)
    {
        var (repository, tenantId, stripe, queue, service) = await CreatePendingRefillFixtureAsync();
        stripe.SetupSequence(s => s.GetRefillPaymentAsync(tenantId, "pi_delayed", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new StripeWalletRefillPayment(firstRead))
            .ReturnsAsync(new StripeWalletRefillPayment(StripeWalletRefillPaymentStatus.Succeeded, 25.42m));

        (await service.TryAutoRefillAsync(tenantId, Guid.NewGuid())).Should().BeFalse();
        (await service.TryAutoRefillAsync(tenantId, Guid.NewGuid())).Should().BeFalse();
        (await service.GetWalletAsync(tenantId)).BalanceUsd.Should().Be(0m);
        queue.Reader.TryRead(out _).Should().BeFalse();

        (await service.TryAutoRefillAsync(tenantId, Guid.NewGuid())).Should().BeTrue();
        (await service.ApplyWebhookPaymentIntentSucceededAsync(tenantId, "pi_delayed", 25.42m, Guid.NewGuid()))
            .Should().BeTrue("a delayed delivery of the same successful payment is idempotent");

        LlmTenantWalletView wallet = await service.GetWalletAsync(tenantId);
        wallet.BalanceUsd.Should().Be(25.42m);
        wallet.AutoRefillsThisUtcMonthCount.Should().Be(1);
        (await repository.LedgerContainsPaymentIntentAsync("pi_delayed")).Should().BeTrue();
        stripe.Verify(s => s.ChargeRefillAsync(tenantId, "cus_test", "pm_test", 50m,
            It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task TryAutoRefillAsync_cancelled_lookup_keeps_the_pending_intent_for_reconciliation()
    {
        var (_, tenantId, stripe, _, service) = await CreatePendingRefillFixtureAsync();
        (await service.TryAutoRefillAsync(tenantId, Guid.NewGuid())).Should().BeFalse();
        stripe.SetupSequence(s => s.GetRefillPaymentAsync(tenantId, "pi_delayed", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new OperationCanceledException())
            .ReturnsAsync(new StripeWalletRefillPayment(StripeWalletRefillPaymentStatus.Succeeded, 50m));

        await Assert.ThrowsAsync<OperationCanceledException>(() => service.TryAutoRefillAsync(tenantId, Guid.NewGuid()));
        (await service.GetWalletAsync(tenantId)).BalanceUsd.Should().Be(0m);
        (await service.TryAutoRefillAsync(tenantId, Guid.NewGuid())).Should().BeTrue();
        (await service.GetWalletAsync(tenantId)).BalanceUsd.Should().Be(50m);
        stripe.Verify(s => s.ChargeRefillAsync(tenantId, "cus_test", "pm_test", 50m,
            It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task TryAutoRefillAsync_failed_intent_leaves_no_credit_and_allows_a_future_attempt()
    {
        var (_, tenantId, stripe, queue, service) = await CreatePendingRefillFixtureAsync();
        (await service.TryAutoRefillAsync(tenantId, Guid.NewGuid())).Should().BeFalse();
        stripe.Setup(s => s.GetRefillPaymentAsync(tenantId, "pi_delayed", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new StripeWalletRefillPayment(StripeWalletRefillPaymentStatus.Failed));

        (await service.TryAutoRefillAsync(tenantId, Guid.NewGuid())).Should().BeFalse();
        (await service.GetWalletAsync(tenantId)).BalanceUsd.Should().Be(0m);
        queue.Reader.TryRead(out _).Should().BeFalse();
        stripe.Verify(s => s.ChargeRefillAsync(tenantId, "cus_test", "pm_test", 50m,
            It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Once);

        stripe.Setup(s => s.ChargeRefillAsync(tenantId, "cus_test", "pm_test", 50m,
                It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(StripeWalletChargeResult.Ok("pi_replacement"));
        (await service.TryAutoRefillAsync(tenantId, Guid.NewGuid())).Should().BeTrue();
        (await service.GetWalletAsync(tenantId)).BalanceUsd.Should().Be(50m);
    }

    private static async Task<(InMemoryLlmTenantWalletRepository Repository, Guid TenantId,
        Mock<IStripeWalletGateway> Stripe, LlmWalletSettlementQueue Queue, LlmTenantWalletService Service)> CreatePendingRefillFixtureAsync()
    {
        InMemoryLlmTenantWalletRepository repository = new();
        Guid tenantId = Guid.NewGuid();
        await repository.GetOrCreateAsync(tenantId);
        await repository.UpdateSettingsAsync(new LlmTenantWalletUpdateSettingsRequest
        {
            TenantId = tenantId,
            AutoReplenishEnabled = true,
            MonthlyCapUsd = 100m,
            StripeCustomerId = "cus_test",
            StripePaymentMethodId = "pm_test",
        });
        Mock<IStripeWalletGateway> stripe = new();
        stripe.Setup(s => s.ChargeRefillAsync(tenantId, "cus_test", "pm_test", 50m,
                It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(StripeWalletChargeResult.AwaitingCompletion("pi_delayed", "processing"));
        LlmWalletSettlementQueue queue = new();
        return (repository, tenantId, stripe, queue, CreateService(repository, stripe.Object, queue));
    }

    [SkippableFact]
    public async Task TryAuthorizeOverageSpendAsync_enqueues_auto_refill_when_debit_drops_balance_below_trigger_threshold()
    {
        InMemoryLlmTenantWalletRepository repository = new();
        Guid tenantId = Guid.NewGuid();

        await repository.GetOrCreateAsync(tenantId, CancellationToken.None);
        await repository.UpdateSettingsAsync(
            new LlmTenantWalletUpdateSettingsRequest
            {
                TenantId = tenantId,
                AutoReplenishEnabled = true,
                MonthlyCapUsd = 100m,
                StripeCustomerId = "cus_test",
                StripePaymentMethodId = "pm_test",
            },
            CancellationToken.None);

        await repository.TryCreditRefillAsync(
            tenantId,
            50m,
            Guid.NewGuid(),
            null,
            int.Parse(TimeProvider.System.GetUtcNow().UtcDateTime.ToString("yyyyMM")),
            [],
            cancellationToken: CancellationToken.None);

        LlmWalletSettlementQueue queue = new();
        LlmTenantWalletService service = CreateService(repository, new Mock<IStripeWalletGateway>().Object, queue: queue);

        bool authorized = await service.TryAuthorizeOverageSpendAsync(tenantId, 30m, CancellationToken.None);

        authorized.Should().BeTrue();
        LlmTenantWalletView view = await service.GetWalletAsync(tenantId, CancellationToken.None);
        view.BalanceUsd.Should().Be(8m);
        view.BalanceUsd.Should().BeLessThan(LlmTenantWalletDefaults.RefillTriggerThresholdUsd);

        queue.Reader.TryRead(out LlmWalletSettlementWorkItem item).Should().BeTrue("overage authorize debits the wallet and must enqueue auto-refill like settlement consume");
        item.Kind.Should().Be(LlmWalletSettlementKind.AutoRefill);
        item.TenantId.Should().Be(tenantId);
    }

    [SkippableFact]
    public async Task TryAuthorizeOverageSpendAsync_parallel_estimates_only_one_succeeds_when_balance_covers_single_estimate()
    {
        InMemoryLlmTenantWalletRepository repository = new();
        Guid tenantId = Guid.NewGuid();

        await repository.TryCreditRefillAsync(tenantId, 70m, Guid.NewGuid(), null, int.Parse(TimeProvider.System.GetUtcNow().UtcDateTime.ToString("yyyyMM")), [], cancellationToken: CancellationToken.None);

        LlmTenantWalletService service = CreateService(repository);

        Task<bool>[] authorizeTasks = new Task<bool>[2];
        authorizeTasks[0] = service.TryAuthorizeOverageSpendAsync(tenantId, 40m, CancellationToken.None);
        authorizeTasks[1] = service.TryAuthorizeOverageSpendAsync(tenantId, 40m, CancellationToken.None);

        bool[] results = await Task.WhenAll(authorizeTasks);

        results.Count(static authorized => authorized).Should().Be(1);
        LlmTenantWalletView view = await service.GetWalletAsync(tenantId, CancellationToken.None);
        view.BalanceUsd.Should().Be(14m);
    }

    [SkippableFact]
    public async Task ConsumeInternalAsync_requeues_settlement_when_optimistic_retries_exhausted()
    {
        Guid tenantId = Guid.NewGuid();
        byte[] rowVersion = BitConverter.GetBytes(1L);
        LlmTenantWalletStateReadModel state = new()
        {
            TenantId = tenantId,
            BalanceUsd = 50m,
            RefillTriggerThresholdUsd = 10m,
            RowVersion = rowVersion,
        };

        Mock<ILlmTenantWalletRepository> repository = new();
        repository
            .Setup(r => r.GetOrCreateAsync(tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(state);
        repository
            .Setup(r => r.TryConsumeAsync(tenantId, 5m, It.IsAny<Guid>(), rowVersion, It.IsAny<CancellationToken>()))
            .ReturnsAsync(LlmTenantWalletConsumeResult.Conflict());

        LlmWalletSettlementQueue queue = new();
        LlmTenantWalletService service = CreateService(repository.Object, new Mock<IStripeWalletGateway>().Object, queue: queue);

        Guid correlationId = Guid.NewGuid();
        await service.ConsumeInternalAsync(tenantId, 5m, correlationId, CancellationToken.None);

        queue.Reader.TryRead(out LlmWalletSettlementWorkItem item).Should().BeTrue();
        item.TenantId.Should().Be(tenantId);
        item.AmountUsd.Should().Be(5m);
        item.CorrelationId.Should().Be(correlationId);
    }

    [SkippableFact]
    public async Task ConsumeInternalAsync_requeues_settlement_when_consume_hits_insufficient_funds()
    {
        InMemoryLlmTenantWalletRepository repository = new();
        Guid tenantId = Guid.NewGuid();
        Guid correlationId = Guid.NewGuid();

        await repository.TryCreditRefillAsync(
            tenantId,
            70m,
            Guid.NewGuid(),
            null,
            int.Parse(TimeProvider.System.GetUtcNow().UtcDateTime.ToString("yyyyMM")),
            [],
            cancellationToken: CancellationToken.None);

        LlmWalletSettlementQueue queue = new();
        LlmTenantWalletService service = CreateService(repository, new Mock<IStripeWalletGateway>().Object, queue: queue);

        bool authorized = await service.TryAuthorizeOverageSpendAsync(tenantId, 40m, CancellationToken.None);
        authorized.Should().BeTrue();

        await service.ConsumeInternalAsync(tenantId, 15m, correlationId, CancellationToken.None);

        queue.Reader.TryRead(out LlmWalletSettlementWorkItem item).Should().BeTrue();
        item.TenantId.Should().Be(tenantId);
        item.AmountUsd.Should().Be(15m);
        item.CorrelationId.Should().Be(correlationId);
        item.AuthorizedUsd.Should().Be(0m);
    }

    [SkippableFact]
    public async Task ReconcileOverageInternalAsync_requeues_settlement_when_credit_retries_exhausted()
    {
        Guid tenantId = Guid.NewGuid();
        byte[] rowVersion = BitConverter.GetBytes(1L);
        LlmTenantWalletStateReadModel state = new()
        {
            TenantId = tenantId,
            BalanceUsd = 10m,
            RowVersion = rowVersion,
        };

        decimal creditUsd =
            LlmTenantWalletDefaults.ApplyOverageMarkup(40m) - LlmTenantWalletDefaults.ApplyOverageMarkup(25m);
        Mock<ILlmTenantWalletRepository> repository = new();
        repository
            .Setup(r => r.GetOrCreateAsync(tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(state);
        repository
            .Setup(r => r.TryCreditAdjustmentAsync(
                tenantId,
                creditUsd,
                It.IsAny<Guid>(),
                rowVersion,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(LlmTenantWalletCreditResult.Conflict());

        LlmWalletSettlementQueue queue = new();
        LlmTenantWalletService service = CreateService(repository.Object, new Mock<IStripeWalletGateway>().Object, queue: queue);

        Guid correlationId = Guid.NewGuid();
        await service.ReconcileOverageInternalAsync(tenantId, 25m, 40m, correlationId, CancellationToken.None);

        queue.Reader.TryRead(out LlmWalletSettlementWorkItem item).Should().BeTrue();
        item.TenantId.Should().Be(tenantId);
        item.AmountUsd.Should().Be(25m);
        item.AuthorizedUsd.Should().Be(40m);
        item.CorrelationId.Should().Be(correlationId);
    }

    [SkippableFact]
    public async Task ReconcileOverageInternalAsync_requeues_settlement_when_delta_consume_insufficient_funds()
    {
        InMemoryLlmTenantWalletRepository repository = new();
        Guid tenantId = Guid.NewGuid();
        Guid correlationId = Guid.NewGuid();

        await repository.TryCreditRefillAsync(
            tenantId,
            70m,
            Guid.NewGuid(),
            null,
            int.Parse(TimeProvider.System.GetUtcNow().UtcDateTime.ToString("yyyyMM")),
            [],
            cancellationToken: CancellationToken.None);

        LlmWalletSettlementQueue queue = new();
        LlmTenantWalletService service = CreateService(repository, new Mock<IStripeWalletGateway>().Object, queue: queue);

        bool authorized = await service.TryAuthorizeOverageSpendAsync(tenantId, 40m, CancellationToken.None);
        authorized.Should().BeTrue();

        await service.ReconcileOverageInternalAsync(tenantId, 55m, 40m, correlationId, CancellationToken.None);

        queue.Reader.TryRead(out LlmWalletSettlementWorkItem item).Should().BeTrue();
        item.TenantId.Should().Be(tenantId);
        item.AmountUsd.Should().Be(55m);
        item.AuthorizedUsd.Should().Be(40m);
        item.CorrelationId.Should().Be(correlationId);
    }

    [SkippableFact]
    public async Task ReconcileOverageInternalAsync_enqueues_auto_refill_when_overage_credit_leaves_balance_below_trigger_threshold()
    {
        InMemoryLlmTenantWalletRepository repository = new();
        Guid tenantId = Guid.NewGuid();

        await repository.GetOrCreateAsync(tenantId, CancellationToken.None);
        await repository.UpdateSettingsAsync(
            new LlmTenantWalletUpdateSettingsRequest
            {
                TenantId = tenantId,
                AutoReplenishEnabled = true,
                MonthlyCapUsd = 100m,
                StripeCustomerId = "cus_test",
                StripePaymentMethodId = "pm_test",
            },
            CancellationToken.None);

        await repository.TryCreditRefillAsync(
            tenantId,
            65m,
            Guid.NewGuid(),
            null,
            int.Parse(TimeProvider.System.GetUtcNow().UtcDateTime.ToString("yyyyMM")),
            [],
            cancellationToken: CancellationToken.None);

        LlmWalletSettlementQueue queue = new();
        LlmTenantWalletService service = CreateService(repository, new Mock<IStripeWalletGateway>().Object, queue: queue);

        bool authorized = await service.TryAuthorizeOverageSpendAsync(tenantId, 40m, CancellationToken.None);
        authorized.Should().BeTrue();

        while (queue.Reader.TryRead(out _))
        {
        }

        await service.ReconcileOverageInternalAsync(tenantId, 39.99m, 40m, Guid.NewGuid(), CancellationToken.None);

        LlmTenantWalletView view = await service.GetWalletAsync(tenantId, CancellationToken.None);
        view.BalanceUsd.Should().BeLessThan(LlmTenantWalletDefaults.RefillTriggerThresholdUsd);

        queue.Reader.TryRead(out LlmWalletSettlementWorkItem item).Should().BeTrue(
            "overage reconciliation credit must enqueue auto-refill when balance remains below the trigger threshold");
        item.Kind.Should().Be(LlmWalletSettlementKind.AutoRefill);
        item.TenantId.Should().Be(tenantId);
    }

    [SkippableFact]
    public async Task ReconcileOverageInternalAsync_credits_wallet_when_actual_less_than_authorized()
    {
        InMemoryLlmTenantWalletRepository repository = new();
        Guid tenantId = Guid.NewGuid();

        await repository.TryCreditRefillAsync(
            tenantId,
            70m,
            Guid.NewGuid(),
            null,
            int.Parse(TimeProvider.System.GetUtcNow().UtcDateTime.ToString("yyyyMM")),
            [],
            cancellationToken: CancellationToken.None);

        LlmTenantWalletService service = CreateService(repository);

        bool authorized = await service.TryAuthorizeOverageSpendAsync(tenantId, 40m, CancellationToken.None);
        authorized.Should().BeTrue();

        await service.ReconcileOverageInternalAsync(tenantId, 25m, 40m, Guid.NewGuid(), CancellationToken.None);

        LlmTenantWalletView view = await service.GetWalletAsync(tenantId, CancellationToken.None);
        view.BalanceUsd.Should().Be(35m);
    }

    [SkippableFact]
    public async Task ReconcileOverageInternalAsync_keeps_minimum_cent_when_actual_usage_rounds_below_one_cent()
    {
        // Default pre-call reservation is 32768 prompt + 8192 completion (LlmMonthlyTenantDollarBudgetOptions).
        // LlmCostEstimator prices that hold at GPT-6.1 Terra short-context $1 / $5 per million. A 200+20
        // completion is still a positive estimate; markup that rounds it to $0.00 credits the entire hold back.
        decimal authorizedUsd = (32_768m * Gpt61AzureOpenAiModels.TerraInputUsdPerMillionTokens
            + 8_192m * Gpt61AzureOpenAiModels.TerraOutputUsdPerMillionTokens) / 1_000_000m;
        decimal actualUsd = (200m * Gpt61AzureOpenAiModels.TerraInputUsdPerMillionTokens
            + 20m * Gpt61AzureOpenAiModels.TerraOutputUsdPerMillionTokens) / 1_000_000m;
        InMemoryLlmTenantWalletRepository repository = new();
        Guid tenantId = Guid.NewGuid();

        await repository.TryCreditRefillAsync(
            tenantId,
            50m,
            Guid.NewGuid(),
            null,
            int.Parse(TimeProvider.System.GetUtcNow().UtcDateTime.ToString("yyyyMM")),
            [],
            cancellationToken: CancellationToken.None);

        LlmTenantWalletService service = CreateService(repository);

        bool authorized = await service.TryAuthorizeOverageSpendAsync(tenantId, authorizedUsd, CancellationToken.None);
        authorized.Should().BeTrue();

        await service.ReconcileOverageInternalAsync(tenantId, actualUsd, authorizedUsd, Guid.NewGuid(), CancellationToken.None);

        LlmTenantWalletView view = await service.GetWalletAsync(tenantId, CancellationToken.None);
        view.BalanceUsd.Should().Be(49.99m);
    }

    [SkippableFact]
    public async Task TryAuthorizeOverageSpendAsync_debits_minimum_cent_instead_of_enqueueing_refill_for_sub_cent_estimate()
    {
        // AssumedMaxPromptTokensPerRequest is validated down to 1. One GPT-6.1 Terra prompt token plus one
        // completion token is $0.000006. Markup rounds that to $0.00, TryConsumeAsync reports balance-after 0,
        // and authorize enqueues a $50 auto-refill without debiting the wallet.
        decimal estimatedUsd = (1m * Gpt61AzureOpenAiModels.TerraInputUsdPerMillionTokens
            + 1m * Gpt61AzureOpenAiModels.TerraOutputUsdPerMillionTokens) / 1_000_000m;
        InMemoryLlmTenantWalletRepository repository = new();
        Guid tenantId = Guid.NewGuid();

        await repository.GetOrCreateAsync(tenantId, CancellationToken.None);
        await repository.UpdateSettingsAsync(
            new LlmTenantWalletUpdateSettingsRequest
            {
                TenantId = tenantId,
                AutoReplenishEnabled = true,
                MonthlyCapUsd = 100m,
                StripeCustomerId = "cus_test",
                StripePaymentMethodId = "pm_test",
            },
            CancellationToken.None);

        await repository.TryCreditRefillAsync(
            tenantId,
            50m,
            Guid.NewGuid(),
            null,
            int.Parse(TimeProvider.System.GetUtcNow().UtcDateTime.ToString("yyyyMM")),
            [],
            cancellationToken: CancellationToken.None);

        LlmWalletSettlementQueue queue = new();
        LlmTenantWalletService service = CreateService(repository, new Mock<IStripeWalletGateway>().Object, queue: queue);

        bool authorized = await service.TryAuthorizeOverageSpendAsync(tenantId, estimatedUsd, CancellationToken.None);

        authorized.Should().BeTrue();
        LlmTenantWalletView view = await service.GetWalletAsync(tenantId, CancellationToken.None);
        view.BalanceUsd.Should().Be(49.99m);
        queue.Reader.TryRead(out _).Should().BeFalse();
    }

    private static LlmTenantWalletService CreateService(
        ILlmTenantWalletRepository repository,
        IStripeWalletGateway stripeGateway,
        LlmWalletSettlementQueue? queue = null,
        TimeProvider? timeProvider = null,
        IStripeWalletPaymentIdentifierGuard? stripePaymentIdentifierGuard = null,
        IStripeLinkedCustomerResolver? stripeLinkedCustomerResolver = null,
        IAuditService? auditService = null)
    {
        LlmWalletSettlementQueue settlementQueue = queue ?? new LlmWalletSettlementQueue();
        Mock<IAuditService> audit = new();
        audit.Setup(a => a.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        IAuditService resolvedAudit = auditService ?? audit.Object;

        TimeProvider resolvedTimeProvider = timeProvider ?? TimeProvider.System;
        IStripeWalletPaymentIdentifierGuard guard = stripePaymentIdentifierGuard ?? new AllowAllStripeWalletPaymentIdentifierGuard();
        IStripeLinkedCustomerResolver linkedCustomerResolver = stripeLinkedCustomerResolver ?? new NoLinkedStripeCustomerResolver();

        LlmTenantWalletRefillStage refillStage = new(
            repository,
            stripeGateway,
            guard,
            resolvedAudit,
            resolvedTimeProvider,
            settlementQueue,
            NullLogger<LlmTenantWalletRefillStage>.Instance);

        return new LlmTenantWalletService(
            new LlmTenantWalletConsumeStage(
                repository,
                settlementQueue,
                guard,
                linkedCustomerResolver,
                NullLogger<LlmTenantWalletConsumeStage>.Instance),
            refillStage,
            new LlmTenantWalletWebhookStage(settlementQueue, refillStage));
    }

    private sealed class NoLinkedStripeCustomerResolver : IStripeLinkedCustomerResolver
    {
        public Task<string?> TryResolveLinkedCustomerIdAsync(Guid tenantId, CancellationToken cancellationToken = default) =>
            Task.FromResult<string?>(null);
    }

    private sealed class AllowAllStripeWalletPaymentIdentifierGuard : IStripeWalletPaymentIdentifierGuard
    {
        public Task<bool> AllowsWalletUpdateAsync(
            Guid tenantId,
            string? stripeCustomerId,
            string? stripePaymentMethodId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(true);
    }

    private static LlmTenantWalletService CreateService(InMemoryLlmTenantWalletRepository repository) =>
        CreateService(repository, new Mock<IStripeWalletGateway>().Object);

    private sealed class FakeTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }
}

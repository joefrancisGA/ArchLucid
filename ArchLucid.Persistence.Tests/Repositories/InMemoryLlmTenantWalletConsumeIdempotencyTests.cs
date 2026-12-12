using ArchLucid.Core.Budgeting;
using ArchLucid.Persistence.Data.Repositories;

using FluentAssertions;

namespace ArchLucid.Persistence.Tests.Repositories;

[Trait("Category", "Unit")]
public sealed class InMemoryLlmTenantWalletConsumeIdempotencyTests
{
    [Fact]
    public async Task TryConsumeAsync_duplicate_correlation_returns_duplicate_without_second_debit()
    {
        InMemoryLlmTenantWalletRepository repository = new();
        Guid tenantId = Guid.NewGuid();
        Guid correlationId = Guid.NewGuid();

        LlmTenantWalletStateReadModel state = await repository.GetOrCreateAsync(tenantId);
        await repository.TryCreditAdjustmentAsync(tenantId, 10m, Guid.NewGuid(), state.RowVersion);

        state = await repository.GetOrCreateAsync(tenantId);

        LlmTenantWalletConsumeResult first = await repository.TryConsumeAsync(tenantId, 3m, correlationId, state.RowVersion);
        first.Succeeded.Should().BeTrue();
        first.BalanceAfterUsd.Should().Be(7m);

        state = await repository.GetOrCreateAsync(tenantId);

        LlmTenantWalletConsumeResult second = await repository.TryConsumeAsync(tenantId, 3m, correlationId, state.RowVersion);
        second.Succeeded.Should().BeFalse();
        second.DuplicateCorrelation.Should().BeTrue();
        second.BalanceAfterUsd.Should().Be(7m);

        (await repository.GetOrCreateAsync(tenantId)).BalanceUsd.Should().Be(7m);
    }
}
using ArchLucid.Application.Budgeting;
using ArchLucid.Core.Budgeting;

namespace ArchLucid.Application.Tests.Budgeting;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class InMemoryLlmMonthlyTenantBudgetReservationStoreTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ReclaimExpiredBatchAsync_retries_an_unconfirmed_release(bool concurrencyConflict)
    {
        DateTimeOffset start = new(2026, 12, 5, 0, 0, 0, TimeSpan.Zero);
        MutableClock clock = new() { UtcNow = start };
        BudgetRepository repository = new(concurrencyConflict);
        InMemoryLlmMonthlyTenantBudgetReservationStore store = new(repository, clock);

        LlmMonthlyTenantBudgetReservationStoreResult reservation = await store.TryReserveAsync(
            new LlmMonthlyTenantBudgetReservationRequest
            {
                ReservationId = Guid.NewGuid(),
                TenantId = Guid.NewGuid(),
                PeriodKey = "2026-12",
                ReserveUsd = 2m,
                HardCapUsd = 20m,
                UtcNow = start,
                ReservationTtl = TimeSpan.FromMinutes(1),
            });
        Assert.True(reservation.Allowed);
        Assert.Equal(2m, repository.ReservedUsd);

        clock.UtcNow = start.AddMinutes(2);
        Assert.Equal(0, (await store.ReclaimExpiredBatchAsync()).ReclaimedCount);
        Assert.Equal(2m, repository.ReservedUsd);
        Assert.Equal(1, repository.SettleAttempts);

        Assert.Equal(1, (await store.ReclaimExpiredBatchAsync()).ReclaimedCount);
        Assert.Equal(0m, repository.ReservedUsd);
        Assert.Equal(2, repository.SettleAttempts);

        Assert.Equal(0, (await store.ReclaimExpiredBatchAsync()).ReclaimedCount);
        Assert.Equal(2, repository.SettleAttempts);
    }

    private sealed class MutableClock : TimeProvider
    {
        public DateTimeOffset UtcNow { get; set; }

        public override DateTimeOffset GetUtcNow() => UtcNow;
    }

    private sealed class BudgetRepository(bool concurrencyConflict) : ILlmTenantBudgetRepository
    {
        public decimal ReservedUsd { get; private set; }

        public int SettleAttempts { get; private set; }

        public Task<LlmTenantBudgetStateReadModel> GetOrCreateAsync(
            Guid tenantId, LlmBudgetPeriod period, string periodKey, CancellationToken cancellationToken = default) =>
            Task.FromResult(new LlmTenantBudgetStateReadModel { ReservedUsd = ReservedUsd });

        public Task<LlmTenantBudgetReserveResult> ReserveAsync(
            LlmTenantBudgetReserveRequest request, CancellationToken cancellationToken = default)
        {
            ReservedUsd += request.ReserveUsd;
            return Task.FromResult(new LlmTenantBudgetReserveResult
            {
                NewState = new LlmTenantBudgetStateReadModel { ReservedUsd = ReservedUsd },
            });
        }

        public Task<LlmTenantBudgetSettleResult> SettleAsync(
            LlmTenantBudgetSettleRequest request, CancellationToken cancellationToken = default)
        {
            SettleAttempts++;
            if (SettleAttempts == 1)
            {
                return Task.FromResult(new LlmTenantBudgetSettleResult { ConcurrencyConflict = concurrencyConflict });
            }

            Assert.Equal(0m, request.ActualUsd);
            Assert.Equal(2m, request.ReleaseReservedUsd);
            ReservedUsd -= request.ReleaseReservedUsd;
            return Task.FromResult(new LlmTenantBudgetSettleResult
            {
                NewState = new LlmTenantBudgetStateReadModel { ReservedUsd = ReservedUsd },
            });
        }

        public Task<string> GetSqlUtcMonthlyPeriodKeyAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult("2026-12");
    }
}

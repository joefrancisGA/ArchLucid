using ArchLucid.Application.Architecture;
using ArchLucid.Core.QuickScan;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Architecture;

[Trait("Category", "Unit")]
public sealed class InMemoryQuickScanGlobalBudgetSnapshotTests
{
    private static readonly DateTimeOffset BaseUtc = new(2026, 7, 20, 14, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task GetBucketSnapshotAsync_reports_expired_pending_without_mutating_buckets()
    {
        InMemoryQuickScanGlobalBudgetReservationStore store = new();
        await ReserveAsync(store, "expiring", 2m, TimeSpan.FromMinutes(5));
        await ReserveAsync(store, "active", 3m, TimeSpan.FromMinutes(30));

        DateTimeOffset snapshotUtc = BaseUtc.AddMinutes(10);
        QuickScanGlobalBudgetBucketSnapshot first = await store.GetBucketSnapshotAsync(snapshotUtc);
        QuickScanGlobalBudgetBucketSnapshot second = await store.GetBucketSnapshotAsync(snapshotUtc);

        first.ExpiredPendingReservationCount.Should().Be(1);
        first.PendingReservationCount.Should().Be(2);
        first.HourReservedUsd.Should().Be(5m);
        first.DayReservedUsd.Should().Be(5m);
        second.Should().BeEquivalentTo(first);
    }

    [Fact]
    public async Task Reconciliation_after_a_snapshot_releases_only_expired_reservations()
    {
        InMemoryQuickScanGlobalBudgetReservationStore store = new();
        await ReserveAsync(store, "expiring", 2m, TimeSpan.FromMinutes(5));
        await ReserveAsync(store, "active", 3m, TimeSpan.FromMinutes(30));

        DateTimeOffset snapshotUtc = BaseUtc.AddMinutes(10);
        await store.GetBucketSnapshotAsync(snapshotUtc);
        QuickScanBudgetReconciliationResult reconciliation = await store.ReconcileExpiredReservationsAsync(snapshotUtc);
        QuickScanGlobalBudgetBucketSnapshot after = await store.GetBucketSnapshotAsync(snapshotUtc);

        reconciliation.ExpiredReservationCount.Should().Be(1);
        after.ExpiredPendingReservationCount.Should().Be(0);
        after.PendingReservationCount.Should().Be(1);
        after.HourReservedUsd.Should().Be(3m);
        after.DayReservedUsd.Should().Be(3m);
    }

    private static async Task ReserveAsync(
        InMemoryQuickScanGlobalBudgetReservationStore store,
        string key,
        decimal amount,
        TimeSpan ttl)
    {
        QuickScanGlobalBudgetReservationStoreResult reserved = await store.TryReserveAsync(
            new QuickScanGlobalBudgetReservationRequest
            {
                ReservationId = Guid.NewGuid(),
                IdempotencyKey = key,
                UtcNow = BaseUtc,
                ReserveUsd = amount,
                MaxHourUsd = 10m,
                MaxDayUsd = 25m,
                AccountingGracePercent = 0m,
                ReservationTtl = ttl,
            });

        reserved.Allowed.Should().BeTrue();
    }
}

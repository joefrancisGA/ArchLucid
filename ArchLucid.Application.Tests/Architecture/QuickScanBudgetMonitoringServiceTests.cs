using ArchLucid.Application.Architecture;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.QuickScan;

using FluentAssertions;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using Moq;

namespace ArchLucid.Application.Tests.Architecture;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class QuickScanBudgetMonitoringServiceTests
{
    [Fact]
    public async Task ReconcileAsync_releases_expired_pending_reservations()
    {
        InMemoryQuickScanGlobalBudgetReservationStore budgetStore = new();
        InMemoryQuickScanUsageRecordStore usageStore = new();
        FakeTimeProvider time = new(DateTimeOffset.Parse("2026-08-12T12:00:00Z"));

        QuickScanGlobalBudgetReservationRequest request = new()
        {
            ReservationId = Guid.NewGuid(),
            IdempotencyKey = "idem-1",
            UtcNow = time.GetUtcNow(),
            ReserveUsd = 1.25m,
            MaxHourUsd = 10m,
            MaxDayUsd = 20m,
            AccountingGracePercent = 0m,
            ReservationTtl = TimeSpan.FromMinutes(5),
        };

        await budgetStore.TryReserveAsync(request, CancellationToken.None);

        time.Advance(TimeSpan.FromMinutes(10));

        QuickScanBudgetMonitoringService sut = CreateSut(budgetStore, usageStore, time);

        QuickScanBudgetReconciliationResult result = await sut.ReconcileAsync(CancellationToken.None);

        result.ExpiredReservationCount.Should().Be(1);

        QuickScanBudgetMonitoringSnapshot snapshot = await sut.GetSnapshotAsync(CancellationToken.None);

        snapshot.Buckets.HourReservedUsd.Should().Be(0m);
        snapshot.Buckets.PendingReservationCount.Should().Be(0);
    }

    [Fact]
    public async Task GetSnapshotAsync_returns_recent_usage_records()
    {
        InMemoryQuickScanGlobalBudgetReservationStore budgetStore = new();
        InMemoryQuickScanUsageRecordStore usageStore = new();
        FakeTimeProvider time = new(DateTimeOffset.Parse("2026-08-12T12:00:00Z"));

        await usageStore.InsertAsync(
            new QuickScanUsageRecord
            {
                Status = "success",
                RouteKind = "marketing",
                ClientIpHash = "abc",
                SessionIdHash = "def",
                OccurredUtc = time.GetUtcNow(),
            },
            CancellationToken.None);

        QuickScanBudgetMonitoringService sut = CreateSut(budgetStore, usageStore, time);

        QuickScanBudgetMonitoringSnapshot snapshot = await sut.GetSnapshotAsync(CancellationToken.None);

        snapshot.RecentUsage.Should().ContainSingle(row => row.Status == "success");
        snapshot.SafetyEnabled.Should().BeTrue();
    }

    [Fact]
    public async Task Same_window_reconciliation_keeps_pending_settled_and_expired_amounts_separate()
    {
        InMemoryQuickScanGlobalBudgetReservationStore budgetStore = new();
        InMemoryQuickScanUsageRecordStore usageStore = new();
        FakeTimeProvider time = new(DateTimeOffset.Parse("2026-08-12T12:00:00Z"));
        QuickScanBudgetMonitoringService sut = CreateSut(budgetStore, usageStore, time);

        async Task<Guid> ReserveAsync(decimal usd, int ttlMinutes)
        {
            Guid id = Guid.NewGuid();
            var result = await budgetStore.TryReserveAsync(new()
            {
                ReservationId = id,
                IdempotencyKey = id.ToString(),
                UtcNow = time.GetUtcNow(),
                ReserveUsd = usd,
                MaxHourUsd = 10m,
                MaxDayUsd = 20m,
                AccountingGracePercent = 0m,
                ReservationTtl = TimeSpan.FromMinutes(ttlMinutes),
            });
            result.Allowed.Should().BeTrue();
            return id;
        }

        var settled = await ReserveAsync(2m, 15);
        var expiring = await ReserveAsync(1.25m, 5);
        await ReserveAsync(0.50m, 15);
        await budgetStore.CommitAsync(settled, 0.75m);
        await usageStore.InsertAsync(new QuickScanUsageRecord
        {
            ReservationId = settled, Status = "success", RouteKind = "marketing",
            ClientIpHash = "fixture", SessionIdHash = "fixture",
            ReservedUsd = 2m, ActualCostUsd = 0.75m, OccurredUtc = time.GetUtcNow(),
        });

        var before = await sut.GetSnapshotAsync();
        time.Advance(TimeSpan.FromMinutes(6));
        var reconciliation = await sut.ReconcileAsync();
        // A late settlement cannot charge an already expired reservation.
        await budgetStore.CommitAsync(expiring, 1.25m);
        var after = await sut.GetSnapshotAsync();

        before.Buckets.HourBucketKey.Should().Be(after.Buckets.HourBucketKey);
        before.Buckets.DayBucketKey.Should().Be(after.Buckets.DayBucketKey);
        before.Buckets.HourReservedUsd.Should().Be(1.75m);
        after.Buckets.HourReservedUsd.Should().Be(0.50m);
        after.Buckets.DayReservedUsd.Should().Be(0.50m);
        reconciliation.ExpiredReservationCount.Should().Be(1);
        after.LastReconciliationExpiredCount.Should().Be(1);
        after.Buckets.PendingReservationCount.Should().Be(1);
        before.Buckets.HourCommittedUsd.Should().Be(0.75m);
        after.Buckets.HourCommittedUsd.Should().Be(0.75m);
        after.Buckets.DayCommittedUsd.Should().Be(0.75m);
        after.RecentUsage.Should().ContainSingle(row => row.ReservationId == settled
            && row.ReservedUsd == 2m && row.ActualCostUsd == 0.75m);
        (await sut.ReconcileAsync()).ExpiredReservationCount.Should().Be(0);
    }

    private static QuickScanBudgetMonitoringService CreateSut(
        IQuickScanGlobalBudgetReservationStore budgetStore,
        IQuickScanUsageRecordStore usageStore,
        TimeProvider timeProvider)
    {
        IOptionsMonitor<QuickScanSafetyOptions> options = new TestSafetyOptionsMonitor(
            new QuickScanSafetyOptions
            {
                Enabled = true,
                GlobalBudget = new QuickScanSafetyGlobalBudgetLimits
                {
                    MaxAnonymousSpendPerHour = 25m,
                    MaxAnonymousSpendPerDay = 100m,
                },
            });

        Mock<IQuickScanSafetyOperationalStateProvider> operational = new();
        operational
            .Setup(p => p.GetSnapshotAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                new QuickScanSafetyOperationalSnapshot
                {
                    Mode = QuickScanSafetyOperationalMode.Normal,
                    AnonymousExecutionAllowed = true,
                    SampleResultAvailable = true,
                    PublicMessage = string.Empty,
                    StoreHealthy = true,
                });

        return new QuickScanBudgetMonitoringService(
            options,
            budgetStore,
            usageStore,
            operational.Object,
            NullLogger<QuickScanBudgetMonitoringService>.Instance,
            timeProvider);
    }

    private sealed class FakeTimeProvider(DateTimeOffset start) : TimeProvider
    {
        private DateTimeOffset _utcNow = start;

        public override DateTimeOffset GetUtcNow() => _utcNow;

        public void Advance(TimeSpan delta) => _utcNow += delta;
    }

    private sealed class TestSafetyOptionsMonitor(QuickScanSafetyOptions value) : IOptionsMonitor<QuickScanSafetyOptions>
    {
        public QuickScanSafetyOptions CurrentValue => value;

        public QuickScanSafetyOptions Get(string? name) => value;

        public IDisposable? OnChange(Action<QuickScanSafetyOptions, string?> listener) => null;
    }
}

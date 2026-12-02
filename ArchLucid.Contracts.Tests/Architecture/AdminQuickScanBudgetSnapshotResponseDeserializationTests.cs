using System.Text.Json;

using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Common;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Architecture;

[Trait("Category", "Unit")]
public sealed class AdminQuickScanBudgetSnapshotResponseDeserializationTests
{
    [Fact]
    public void Deserialize_null_recent_usage_yields_empty_list_not_null()
    {
        const string json = """
            {
              "safetyEnabled": true,
              "operationalMode": "normal",
              "hourlyCeilingUsd": 10,
              "dailyCeilingUsd": 100,
              "hourBucketKey": "2026-10-29T12",
              "dayBucketKey": "2026-10-29",
              "hourReservedUsd": 0,
              "hourCommittedUsd": 0,
              "dayReservedUsd": 0,
              "dayCommittedUsd": 0,
              "pendingReservationCount": 0,
              "expiredPendingReservationCount": 0,
              "lastReconciliationExpiredCount": 0,
              "recentUsage": null
            }
            """;

        AdminQuickScanBudgetSnapshotResponse? response =
            JsonSerializer.Deserialize<AdminQuickScanBudgetSnapshotResponse>(json, ContractJson.CamelCaseCompact);

        response.Should().NotBeNull();
        response!.RecentUsage.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_populated_usage_preserves_reservation_and_actual_cost()
    {
        const string json = """
            {
              "safetyEnabled": true,
              "operationalMode": "normal",
              "hourlyCeilingUsd": 10,
              "dailyCeilingUsd": 100,
              "hourBucketKey": "2026-10-29T12",
              "dayBucketKey": "2026-10-29",
              "hourReservedUsd": 0.60,
              "hourCommittedUsd": 0.45,
              "dayReservedUsd": 1.20,
              "dayCommittedUsd": 0.95,
              "pendingReservationCount": 2,
              "expiredPendingReservationCount": 0,
              "lastReconciliationExpiredCount": 0,
              "recentUsage": [{
                "occurredUtc": "2026-10-29T12:30:00Z",
                "status": "committed",
                "routeKind": "live",
                "reservationId": "10000000-0000-0000-0000-000000000001",
                "reservedUsd": 0.30,
                "actualCostUsd": 0.15,
                "durationMs": 120
              }]
            }
            """;

        AdminQuickScanBudgetSnapshotResponse response =
            JsonSerializer.Deserialize<AdminQuickScanBudgetSnapshotResponse>(json, ContractJson.CamelCaseCompact)!;

        AdminQuickScanUsageRecordRow row = response.RecentUsage.Should().ContainSingle().Which;
        row.ReservationId.Should().Be(Guid.Parse("10000000-0000-0000-0000-000000000001"));
        row.ReservedUsd.Should().Be(0.30m);
        row.ActualCostUsd.Should().Be(0.15m);
    }
}

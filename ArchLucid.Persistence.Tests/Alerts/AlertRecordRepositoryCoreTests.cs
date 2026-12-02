using ArchLucid.Persistence.Alerts;

using FluentAssertions;

namespace ArchLucid.Persistence.Tests.Alerts;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class AlertRecordRepositoryCoreTests
{
    [Fact]
    public void ValidateAlertKeysetCursor_rejects_partial()
    {
        Action act = () => AlertRecordRepositoryCore.ValidateAlertKeysetCursor(DateTime.UtcNow, null);

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void IsOpenForDedup_matches_open_and_acknowledged_only()
    {
        AlertRecordRepositoryCore.IsOpenForDedup(AlertStatus.Open).Should().BeTrue();
        AlertRecordRepositoryCore.IsOpenForDedup(AlertStatus.Acknowledged).Should().BeTrue();
        AlertRecordRepositoryCore.IsOpenForDedup(AlertStatus.Resolved).Should().BeFalse();
    }

    [Fact]
    public void SelectOpenByDeduplicationKey_prefers_latest_created()
    {
        Guid tenantId = Guid.NewGuid();
        Guid workspaceId = Guid.NewGuid();
        Guid projectId = Guid.NewGuid();
        const string key = "dedupe-key";

        List<AlertRecord> alerts =
        [
            CreateAlert(tenantId, workspaceId, projectId, key, AlertStatus.Open, DateTime.UtcNow.AddMinutes(-5)),
            CreateAlert(tenantId, workspaceId, projectId, key, AlertStatus.Acknowledged, DateTime.UtcNow),
        ];

        AlertRecord? match = AlertRecordRepositoryCore.SelectOpenByDeduplicationKey(
            alerts,
            tenantId,
            workspaceId,
            projectId,
            key);

        match.Should().NotBeNull();
        match!.Status.Should().Be(AlertStatus.Acknowledged);
    }

    [Fact]
    public void ComputeInboxSummary_counts_blocking_open_high_and_critical()
    {
        Guid scopeId = Guid.NewGuid();

        List<AlertRecord> alerts =
        [
            CreateAlert(scopeId, scopeId, scopeId, "a", AlertStatus.Open, DateTime.UtcNow, AlertSeverity.High),
            CreateAlert(scopeId, scopeId, scopeId, "b", AlertStatus.Open, DateTime.UtcNow, AlertSeverity.Critical),
            CreateAlert(scopeId, scopeId, scopeId, "c", AlertStatus.Open, DateTime.UtcNow, AlertSeverity.Info),
            CreateAlert(scopeId, scopeId, scopeId, "d", AlertStatus.Resolved, DateTime.UtcNow),
        ];

        AlertsInboxSummaryDto summary = AlertRecordRepositoryCore.ComputeInboxSummary(alerts);

        summary.OpenCount.Should().Be(3);
        summary.ResolvedCount.Should().Be(1);
        summary.BlockingCount.Should().Be(2);
    }

    [Fact]
    public void OrderForInbox_uses_sql_guid_order_for_equal_timestamps()
    {
        AlertRecord[] alerts = CreateEqualTimestampAlerts();

        AlertRecordRepositoryCore.OrderForInbox(alerts)
            .Should().Equal(alerts[1], alerts[0]);
    }

    [Fact]
    public void FilterKeysetAfterCursor_returns_next_sql_guid_for_equal_timestamps()
    {
        AlertRecord[] alerts = CreateEqualTimestampAlerts();

        AlertRecordRepositoryCore.FilterKeysetAfterCursor(alerts, alerts[1].CreatedUtc, alerts[1].AlertId)
            .Should().Equal(alerts[0]);
    }

    private static AlertRecord[] CreateEqualTimestampAlerts()
    {
        DateTime createdUtc = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        // SQL Server gives the last six bytes priority when ordering uniqueidentifier values.
        return
        [
            new AlertRecord { AlertId = Guid.Parse("10000000-0000-0000-0000-000000000000"), CreatedUtc = createdUtc },
            new AlertRecord { AlertId = Guid.Parse("00000000-0000-0000-0000-000000000001"), CreatedUtc = createdUtc },
        ];
    }

    private static AlertRecord CreateAlert(
        Guid tenantId,
        Guid workspaceId,
        Guid projectId,
        string dedupeKey,
        string status,
        DateTime createdUtc,
        string severity = AlertSeverity.Warning)
    {
        return new AlertRecord
        {
            TenantId = tenantId,
            WorkspaceId = workspaceId,
            ProjectId = projectId,
            DeduplicationKey = dedupeKey,
            Status = status,
            Severity = severity,
            CreatedUtc = createdUtc,
            Title = "title",
            Category = "cat",
            TriggerValue = "1",
            Description = "desc",
        };
    }
}

using System.Globalization;
using System.Text.Json;

using ArchLucid.Contracts.Alerts;
using ArchLucid.Contracts.Common;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Alerts;

[Trait("Category", "Unit")]
public sealed class AlertRecordDeserializationTests
{
    private const string PopulatedRecordJson = """
        {
          "alertId": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
          "ruleId": "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb",
          "tenantId": "cccccccc-cccc-cccc-cccc-cccccccccccc",
          "workspaceId": "dddddddd-dddd-dddd-dddd-dddddddddddd",
          "projectId": "eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee",
          "runId": "ffffffff-ffff-ffff-ffff-ffffffffffff",
          "title": "Disk pressure",
          "category": "CompositeAlert",
          "severity": "High",
          "status": "Acknowledged",
          "triggerValue": "92",
          "description": "Volume exceeded the threshold",
          "createdUtc": "2026-12-11T15:00:00Z",
          "deduplicationKey": "disk-pressure",
          "isArchived": true
        }
        """;

    [Fact]
    public void Deserialize_null_status_yields_open_not_null()
    {
        const string json = """
            {
              "alertId": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
              "ruleId": "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb",
              "tenantId": "cccccccc-cccc-cccc-cccc-cccccccccccc",
              "workspaceId": "dddddddd-dddd-dddd-dddd-dddddddddddd",
              "projectId": "eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee",
              "title": "t",
              "category": "c",
              "severity": "High",
              "status": null,
              "triggerValue": "v"
            }
            """;

        AlertRecord? record = Deserialize(json);

        record.Should().NotBeNull();
        record!.Status.Should().Be(AlertStatus.Open);
    }

    [Fact]
    public void Deserialize_null_title_yields_empty_string_not_null()
    {
        const string json = """
            {
              "alertId": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
              "ruleId": "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb",
              "tenantId": "cccccccc-cccc-cccc-cccc-cccccccccccc",
              "workspaceId": "dddddddd-dddd-dddd-dddd-dddddddddddd",
              "projectId": "eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee",
              "title": null,
              "category": "c",
              "severity": "High",
              "triggerValue": "v"
            }
            """;

        AlertRecord? record = Deserialize(json);

        record.Should().NotBeNull();
        record!.Title.Should().BeEmpty();
    }

    [Fact]
    public void Deserialize_null_trigger_value_yields_empty_string_not_null()
    {
        const string json = """
            {
              "alertId": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
              "ruleId": "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb",
              "tenantId": "cccccccc-cccc-cccc-cccc-cccccccccccc",
              "workspaceId": "dddddddd-dddd-dddd-dddd-dddddddddddd",
              "projectId": "eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee",
              "title": "t",
              "category": "c",
              "severity": "High",
              "triggerValue": null
            }
            """;

        AlertRecord? record = Deserialize(json);

        record.Should().NotBeNull();
        record!.TriggerValue.Should().BeEmpty();
    }

    [Fact]
    public void Deserialize_null_category_dedup_key_and_description_yields_empty_strings_not_null()
    {
        const string json = """
            {
              "alertId": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
              "ruleId": "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb",
              "tenantId": "cccccccc-cccc-cccc-cccc-cccccccccccc",
              "workspaceId": "dddddddd-dddd-dddd-dddd-dddddddddddd",
              "projectId": "eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee",
              "title": "t",
              "category": null,
              "severity": "High",
              "triggerValue": "v",
              "description": null,
              "deduplicationKey": null
            }
            """;

        AlertRecord? record = Deserialize(json);

        record.Should().NotBeNull();
        record!.Category.Should().BeEmpty();
        record.Description.Should().BeEmpty();
        record.DeduplicationKey.Should().BeEmpty();
    }

    [Fact]
    public void Deserialize_null_severity_yields_empty_string_not_null()
    {
        const string json = """
            {
              "title": "t",
              "severity": null
            }
            """;

        AlertRecord? record = Deserialize(json);

        record.Should().NotBeNull();
        record!.Severity.Should().BeEmpty();
        record.Title.Should().Be("t");
    }

    [Fact]
    public void Deserialize_omitted_payload_keeps_construction_defaults()
    {
        AlertRecord? record = Deserialize("{}");

        record.Should().NotBeNull();
        // Omitted members never call the setters, so the field initializers remain.
        record!.Status.Should().Be(AlertStatus.Open);
        record.Title.Should().BeEmpty();
        record.Category.Should().BeEmpty();
        record.Severity.Should().BeEmpty();
        record.TriggerValue.Should().BeEmpty();
        record.Description.Should().BeEmpty();
        record.DeduplicationKey.Should().BeEmpty();
        record.IsArchived.Should().BeFalse();
        record.RunId.Should().BeNull();
        record.AlertId.Should().NotBe(Guid.Empty);
        record.CreatedUtc.Kind.Should().Be(DateTimeKind.Utc);
        record.CreatedUtc.Should().BeAfter(DateTime.UtcNow.AddMinutes(-1));
    }

    [Fact]
    public void Deserialize_omitted_payloads_keep_distinct_alert_ids()
    {
        AlertRecord? first = Deserialize("{}");
        AlertRecord? second = Deserialize("{}");

        first.Should().NotBeNull();
        second.Should().NotBeNull();
        // AlertId is assigned when the record is constructed, not from a shared empty Guid.
        first!.AlertId.Should().NotBe(second!.AlertId);
    }

    [Fact]
    public void Deserialize_round_trips_populated_record()
    {
        AlertRecord? record = Deserialize(PopulatedRecordJson);

        record.Should().NotBeNull();
        string roundTrip = JsonSerializer.Serialize(record, ContractJson.Default);
        AlertRecord? restored = Deserialize(roundTrip);
        DateTime createdUtc = DateTime.Parse(
            "2026-12-11T15:00:00Z",
            CultureInfo.InvariantCulture,
            DateTimeStyles.RoundtripKind);

        restored.Should().NotBeNull();
        restored!.AlertId.Should().Be(Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"));
        restored.RuleId.Should().Be(Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"));
        restored.TenantId.Should().Be(Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc"));
        restored.WorkspaceId.Should().Be(Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd"));
        restored.ProjectId.Should().Be(Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee"));
        restored.RunId.Should().Be(Guid.Parse("ffffffff-ffff-ffff-ffff-ffffffffffff"));
        restored.Title.Should().Be("Disk pressure");
        restored.Category.Should().Be("CompositeAlert");
        restored.Severity.Should().Be("High");
        restored.Status.Should().Be(AlertStatus.Acknowledged);
        restored.TriggerValue.Should().Be("92");
        restored.Description.Should().Be("Volume exceeded the threshold");
        restored.CreatedUtc.Should().Be(createdUtc);
        restored.DeduplicationKey.Should().Be("disk-pressure");
        restored.IsArchived.Should().BeTrue();
    }

    private static AlertRecord? Deserialize(string json)
    {
        return JsonSerializer.Deserialize<AlertRecord>(json, ContractJson.Default);
    }
}

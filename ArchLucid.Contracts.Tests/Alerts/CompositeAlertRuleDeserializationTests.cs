using System.Globalization;
using System.Text.Json;

using ArchLucid.Contracts.Alerts;
using ArchLucid.Contracts.Alerts.Composite;
using ArchLucid.Contracts.Common;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Alerts;

[Trait("Category", "Unit")]
public sealed class CompositeAlertRuleDeserializationTests
{
    private const string PopulatedRuleJson = """
        {
          "compositeRuleId": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
          "tenantId": "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb",
          "workspaceId": "cccccccc-cccc-cccc-cccc-cccccccccccc",
          "projectId": "dddddddd-dddd-dddd-dddd-dddddddddddd",
          "name": "Disk pressure",
          "severity": "Critical",
          "operator": "Or",
          "isEnabled": false,
          "suppressionWindowMinutes": 30,
          "cooldownMinutes": 5,
          "reopenDeltaThreshold": 1.5,
          "dedupeScope": "RuleOnly",
          "targetChannelType": "Email",
          "createdUtc": "2026-12-11T16:00:00Z",
          "conditions": [
            {
              "conditionId": "eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee",
              "metricType": "CostIncreasePercent",
              "operator": "GreaterThan",
              "thresholdValue": 12.5
            }
          ]
        }
        """;

    [Fact]
    public void Deserialize_null_conditions_yields_empty_list_not_null()
    {
        const string json = """
            {
              "name": "test",
              "conditions": null
            }
            """;

        CompositeAlertRule? result = Deserialize(json);

        result.Should().NotBeNull();
        result!.Conditions.Should().NotBeNull().And.BeEmpty();
        result.Name.Should().Be("test");
    }

    [Fact]
    public void Deserialize_null_name_stays_null()
    {
        const string json = """
            {
              "name": null
            }
            """;

        CompositeAlertRule? result = Deserialize(json);

        result.Should().NotBeNull();
        // Name has no coalesce setter, so a present JSON null stays null.
        result!.Name.Should().BeNull();
    }

    [Fact]
    public void Deserialize_omitted_payload_keeps_construction_defaults()
    {
        CompositeAlertRule? result = Deserialize("{}");

        result.Should().NotBeNull();
        // Omitted members never call the setters, so the property initializers remain.
        result!.CompositeRuleId.Should().NotBe(Guid.Empty);
        result.Name.Should().BeNull();
        result.Severity.Should().Be(AlertSeverity.Warning);
        result.Operator.Should().Be(CompositeOperator.And);
        result.IsEnabled.Should().BeTrue();
        result.SuppressionWindowMinutes.Should().Be(1440);
        result.CooldownMinutes.Should().Be(60);
        result.ReopenDeltaThreshold.Should().Be(0m);
        result.DedupeScope.Should().Be(CompositeDedupeScope.RuleAndRun);
        result.TargetChannelType.Should().Be("AlertRouting");
        result.Conditions.Should().NotBeNull().And.BeEmpty();
        result.CreatedUtc.Kind.Should().Be(DateTimeKind.Utc);
        result.CreatedUtc.Should().BeAfter(DateTime.UtcNow.AddMinutes(-1));
    }

    [Fact]
    public void Deserialize_omitted_payloads_keep_distinct_rule_ids()
    {
        CompositeAlertRule? first = Deserialize("{}");
        CompositeAlertRule? second = Deserialize("{}");

        first.Should().NotBeNull();
        second.Should().NotBeNull();
        // CompositeRuleId is assigned when the rule is constructed, not from a shared empty Guid.
        first!.CompositeRuleId.Should().NotBe(second!.CompositeRuleId);
    }

    [Fact]
    public void Deserialize_round_trips_populated_rule()
    {
        CompositeAlertRule? result = Deserialize(PopulatedRuleJson);

        result.Should().NotBeNull();
        string roundTrip = JsonSerializer.Serialize(result, ContractJson.Default);
        CompositeAlertRule? restored = Deserialize(roundTrip);
        DateTime createdUtc = DateTime.Parse(
            "2026-12-11T16:00:00Z",
            CultureInfo.InvariantCulture,
            DateTimeStyles.RoundtripKind);

        restored.Should().NotBeNull();
        restored!.CompositeRuleId.Should().Be(Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"));
        restored.TenantId.Should().Be(Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"));
        restored.WorkspaceId.Should().Be(Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc"));
        restored.ProjectId.Should().Be(Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd"));
        restored.Name.Should().Be("Disk pressure");
        restored.Severity.Should().Be(AlertSeverity.Critical);
        restored.Operator.Should().Be(CompositeOperator.Or);
        restored.IsEnabled.Should().BeFalse();
        restored.SuppressionWindowMinutes.Should().Be(30);
        restored.CooldownMinutes.Should().Be(5);
        restored.ReopenDeltaThreshold.Should().Be(1.5m);
        restored.DedupeScope.Should().Be(CompositeDedupeScope.RuleOnly);
        restored.TargetChannelType.Should().Be("Email");
        restored.CreatedUtc.Should().Be(createdUtc);
        restored.Conditions.Should().ContainSingle();
        AlertRuleCondition condition = restored.Conditions[0];
        condition.ConditionId.Should().Be(Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee"));
        condition.MetricType.Should().Be(AlertMetricType.CostIncreasePercent);
        condition.Operator.Should().Be(AlertConditionOperator.GreaterThan);
        condition.ThresholdValue.Should().Be(12.5m);
    }

    private static CompositeAlertRule? Deserialize(string json)
    {
        return JsonSerializer.Deserialize<CompositeAlertRule>(json, ContractJson.Default);
    }
}

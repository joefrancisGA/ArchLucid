using System.Text;
using System.Text.Json;

using ArchLucid.Core.Integration;

using FluentAssertions;

namespace ArchLucid.Core.Tests.Integration;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class IntegrationEventServiceBusApplicationPropertiesTests
{
    [Fact]
    public void TryResolveForPublish_governance_promotion_maps_environment_to_user_property()
    {
        byte[] utf8 = Encoding.UTF8.GetBytes(
            JsonSerializer.Serialize(
                new
                {
                    schemaVersion = 1,
                    environment = "Prod"
                }));

        IReadOnlyDictionary<string, object>? props =
            IntegrationEventServiceBusApplicationProperties.TryResolveForPublish(
                IntegrationEventTypes.GovernancePromotionActivatedV1,
                utf8);

        props.Should().NotBeNull();
        props["promotion_environment"].Should().Be("prod");
    }

    [Fact]
    public void TryResolveForPublish_alert_fired_without_severity_or_dedupe_returns_null()
    {
        byte[] utf8 = "{\"schemaVersion\":1}"u8.ToArray();

        IntegrationEventServiceBusApplicationProperties
            .TryResolveForPublish(IntegrationEventTypes.AlertFiredV1, utf8)
            .Should()
            .BeNull();
    }

    [Fact]
    public void TryResolveForPublish_alert_fired_maps_severity_and_deduplication_key()
    {
        byte[] utf8 = Encoding.UTF8.GetBytes(
            JsonSerializer.Serialize(
                new
                {
                    schemaVersion = 1,
                    severity = "High",
                    deduplicationKey = "rule:1:run:a"
                }));

        IReadOnlyDictionary<string, object>? props =
            IntegrationEventServiceBusApplicationProperties.TryResolveForPublish(
                IntegrationEventTypes.AlertFiredV1,
                utf8);

        props.Should().NotBeNull();
        props["severity"].Should().Be("high");
        props["deduplication_key"].Should().Be("rule:1:run:a");
    }

    [Fact]
    public void TryResolveForPublish_alert_fired_maps_PascalCase_severity()
    {
        byte[] utf8 = Encoding.UTF8.GetBytes(
            JsonSerializer.Serialize(
                new
                {
                    schemaVersion = 1,
                    Severity = "Critical",
                    deduplicationKey = "rule:1:run:a"
                }));

        IReadOnlyDictionary<string, object>? props =
            IntegrationEventServiceBusApplicationProperties.TryResolveForPublish(
                IntegrationEventTypes.AlertFiredV1,
                utf8);

        props.Should().NotBeNull();
        props[IntegrationEventServiceBusApplicationProperties.SeverityPropertyName].Should().Be("critical");
    }

    [Fact]
    public void TryResolveForPublish_alert_fired_maps_boolean_severity()
    {
        byte[] utf8 =
            """
            {
              "schemaVersion": 1,
              "severity": true,
              "deduplicationKey": "rule:1:run:a"
            }
            """u8.ToArray();

        IReadOnlyDictionary<string, object>? props =
            IntegrationEventServiceBusApplicationProperties.TryResolveForPublish(
                IntegrationEventTypes.AlertFiredV1,
                utf8);

        props.Should().NotBeNull();
        props[IntegrationEventServiceBusApplicationProperties.SeverityPropertyName].Should().Be("true");
    }

    [Fact]
    public void TryResolveForPublish_alert_resolved_maps_deduplication_key()
    {
        byte[] utf8 = Encoding.UTF8.GetBytes(
            JsonSerializer.Serialize(
                new
                {
                    schemaVersion = 1,
                    deduplicationKey = " k "
                }));

        IReadOnlyDictionary<string, object>? props =
            IntegrationEventServiceBusApplicationProperties.TryResolveForPublish(
                IntegrationEventTypes.AlertResolvedV1,
                utf8);

        props.Should().NotBeNull();
        props[IntegrationEventServiceBusApplicationProperties.DeduplicationKeyPropertyName].Should().Be("k");
    }

    [Fact]
    public void TryResolveForPublish_alert_resolved_maps_numeric_deduplication_key()
    {
        byte[] utf8 = "{\"schemaVersion\":1,\"deduplicationKey\":42424242}"u8.ToArray();

        IReadOnlyDictionary<string, object>? props =
            IntegrationEventServiceBusApplicationProperties.TryResolveForPublish(
                IntegrationEventTypes.AlertResolvedV1,
                utf8);

        props.Should().NotBeNull();
        props[IntegrationEventServiceBusApplicationProperties.DeduplicationKeyPropertyName].Should().Be("42424242");
    }

    [Fact]
    public void TryResolveForPublish_alert_resolved_maps_boolean_deduplication_key()
    {
        byte[] utf8 = "{\"schemaVersion\":1,\"deduplicationKey\":true}"u8.ToArray();

        IReadOnlyDictionary<string, object>? props =
            IntegrationEventServiceBusApplicationProperties.TryResolveForPublish(
                IntegrationEventTypes.AlertResolvedV1,
                utf8);

        props.Should().NotBeNull();
        props[IntegrationEventServiceBusApplicationProperties.DeduplicationKeyPropertyName].Should().Be("true");
    }

    [Fact]
    public void TryResolveForPublish_alert_resolved_maps_string_encoded_on_deduplication_key()
    {
        byte[] utf8 = "{\"schemaVersion\":1,\"deduplicationKey\":\"on\"}"u8.ToArray();

        IReadOnlyDictionary<string, object>? props =
            IntegrationEventServiceBusApplicationProperties.TryResolveForPublish(
                IntegrationEventTypes.AlertResolvedV1,
                utf8);

        props.Should().NotBeNull();
        props[IntegrationEventServiceBusApplicationProperties.DeduplicationKeyPropertyName].Should().Be("true");
    }

    [Fact]
    public void TryResolveForPublish_alert_resolved_maps_whole_number_double_deduplication_key()
    {
        byte[] utf8 = "{\"schemaVersion\":1,\"deduplicationKey\":42424242.0}"u8.ToArray();

        IReadOnlyDictionary<string, object>? props =
            IntegrationEventServiceBusApplicationProperties.TryResolveForPublish(
                IntegrationEventTypes.AlertResolvedV1,
                utf8);

        props.Should().NotBeNull();
        props[IntegrationEventServiceBusApplicationProperties.DeduplicationKeyPropertyName].Should().Be("42424242");
    }

    [Fact]
    public void TryResolveForPublish_alert_resolved_maps_string_encoded_whole_number_double_deduplication_key()
    {
        byte[] utf8 = "{\"schemaVersion\":1,\"deduplicationKey\":\"42424242.0\"}"u8.ToArray();

        IReadOnlyDictionary<string, object>? props =
            IntegrationEventServiceBusApplicationProperties.TryResolveForPublish(
                IntegrationEventTypes.AlertResolvedV1,
                utf8);

        props.Should().NotBeNull();
        props[IntegrationEventServiceBusApplicationProperties.DeduplicationKeyPropertyName].Should().Be("42424242");
    }

    [Fact]
    public void TryResolveForPublish_alert_resolved_maps_string_encoded_boolean_deduplication_key()
    {
        byte[] utf8 = "{\"schemaVersion\":1,\"deduplicationKey\":\"True\"}"u8.ToArray();

        IReadOnlyDictionary<string, object>? props =
            IntegrationEventServiceBusApplicationProperties.TryResolveForPublish(
                IntegrationEventTypes.AlertResolvedV1,
                utf8);

        props.Should().NotBeNull();
        props[IntegrationEventServiceBusApplicationProperties.DeduplicationKeyPropertyName].Should().Be("true");
    }

    [Fact]
    public void TryResolveForPublish_alert_fired_maps_whole_number_double_severity()
    {
        byte[] utf8 =
            """
            {
              "schemaVersion": 1,
              "severity": 2.0,
              "deduplicationKey": "rule:1:run:a"
            }
            """u8.ToArray();

        IReadOnlyDictionary<string, object>? props =
            IntegrationEventServiceBusApplicationProperties.TryResolveForPublish(
                IntegrationEventTypes.AlertFiredV1,
                utf8);

        props.Should().NotBeNull();
        props[IntegrationEventServiceBusApplicationProperties.SeverityPropertyName].Should().Be("2");
    }

    [Fact]
    public void TryResolveForPublish_alert_fired_maps_string_encoded_whole_number_double_severity()
    {
        byte[] utf8 =
            """
            {
              "schemaVersion": 1,
              "severity": "2.0",
              "deduplicationKey": "rule:1:run:a"
            }
            """u8.ToArray();

        IReadOnlyDictionary<string, object>? props =
            IntegrationEventServiceBusApplicationProperties.TryResolveForPublish(
                IntegrationEventTypes.AlertFiredV1,
                utf8);

        props.Should().NotBeNull();
        props[IntegrationEventServiceBusApplicationProperties.SeverityPropertyName].Should().Be("2");
    }

    [Theory]
    [InlineData("[]")]
    [InlineData("null")]
    [InlineData("42")]
    [InlineData("\"scalar\"")]
    [InlineData("""{"deduplicationKey":9223372036854775808.0}""")]
    [InlineData("""{"deduplicationKey":42.000000000000000000000000000001}""")]
    public void TryResolveForPublish_invalid_shape_or_out_of_range_number_returns_null(string json)
    {
        IntegrationEventServiceBusApplicationProperties.TryResolveForPublish(IntegrationEventTypes.AlertResolvedV1, Encoding.UTF8.GetBytes(json)).Should().BeNull();
    }

    [Theory]
    [InlineData("""{"deduplicationKey":9007199254740993.0}""", "9007199254740993")]
    [InlineData("""{"deduplicationKey":"9007199254740993.0"}""", "9007199254740993")]
    [InlineData("""{"deduplicationKey":9223372036854775807.0}""", "9223372036854775807")]
    [InlineData("""{"deduplicationKey":"9223372036854775808.0"}""", "9223372036854775808.0")]
    [InlineData("""{"deduplicationKey":"42.000000000000000000000000000001"}""", "42.000000000000000000000000000001")]
    public void TryResolveForPublish_preserves_numeric_identity_without_double_rounding(string json, string expected)
    {
        var result = IntegrationEventServiceBusApplicationProperties.TryResolveForPublish(IntegrationEventTypes.AlertResolvedV1, Encoding.UTF8.GetBytes(json));
        result.Should().NotBeNull();
        result![IntegrationEventServiceBusApplicationProperties.DeduplicationKeyPropertyName].Should().Be(expected);
    }

    [Fact]
    public void TryReadHandlerDispatchStartIndex_returns_zero_when_property_absent()
    {
        IntegrationEventServiceBusApplicationProperties.TryReadHandlerDispatchStartIndex(
                new Dictionary<string, object>(StringComparer.Ordinal))
            .Should()
            .Be(0);
    }

    [Theory]
    [InlineData(2, 2)]
    [InlineData(2L, 2)]
    [InlineData("3", 3)]
    public void TryReadHandlerDispatchStartIndex_parses_supported_property_shapes(object raw, int expected)
    {
        Dictionary<string, object> properties = new(StringComparer.Ordinal)
        {
            [IntegrationEventServiceBusApplicationProperties.HandlerDispatchStartIndexPropertyName] = raw,
        };

        IntegrationEventServiceBusApplicationProperties.TryReadHandlerDispatchStartIndex(properties).Should().Be(expected);
    }
}

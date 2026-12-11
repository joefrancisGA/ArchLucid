using System.Text.Json;

using ArchLucid.Contracts.Alerts.Delivery;
using ArchLucid.Contracts.Common;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Alerts.Delivery;

[Trait("Category", "Unit")]
public sealed class AlertRoutingSignalDeserializationTests
{
    private const string PopulatedSignalJson = """
        {
          "severity": "High",
          "findingType": "security",
          "tags": ["prod", "security"]
        }
        """;

    [Fact]
    public void Deserialize_null_finding_type_yields_empty_string_not_null()
    {
        const string json = """
            {
              "severity": "High",
              "findingType": null,
              "tags": []
            }
            """;

        AlertRoutingSignal? signal = Deserialize(json);

        signal.Should().NotBeNull();
        signal!.FindingType.Should().BeEmpty();
        signal.Severity.Should().Be("High");
    }

    [Fact]
    public void Deserialize_null_severity_yields_empty_string_not_null()
    {
        const string json = """
            {
              "severity": null,
              "findingType": "security",
              "tags": []
            }
            """;

        AlertRoutingSignal? signal = Deserialize(json);

        signal.Should().NotBeNull();
        signal!.Severity.Should().BeEmpty();
        signal.FindingType.Should().Be("security");
    }

    [Fact]
    public void Deserialize_null_tags_yields_empty_list_not_null()
    {
        const string json = """
            {
              "severity": "High",
              "findingType": "security",
              "tags": null
            }
            """;

        AlertRoutingSignal? signal = Deserialize(json);

        signal.Should().NotBeNull();
        signal!.Tags.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_omitted_payload_keeps_empty_defaults()
    {
        AlertRoutingSignal? signal = Deserialize("{}");

        signal.Should().NotBeNull();
        // Omitted members never call the init setters, so the empty field initializers remain.
        signal!.Severity.Should().BeEmpty();
        signal.FindingType.Should().BeEmpty();
        signal.Tags.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_round_trips_populated_signal()
    {
        AlertRoutingSignal? signal = Deserialize(PopulatedSignalJson);

        signal.Should().NotBeNull();
        string roundTrip = JsonSerializer.Serialize(signal, ContractJson.Default);
        AlertRoutingSignal? restored = Deserialize(roundTrip);

        restored.Should().NotBeNull();
        restored!.Severity.Should().Be("High");
        restored.FindingType.Should().Be("security");
        restored.Tags.Should().Equal("prod", "security");
    }

    private static AlertRoutingSignal? Deserialize(string json)
    {
        return JsonSerializer.Deserialize<AlertRoutingSignal>(json, ContractJson.Default);
    }
}

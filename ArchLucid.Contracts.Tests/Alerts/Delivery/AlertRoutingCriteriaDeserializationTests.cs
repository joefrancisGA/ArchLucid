using System.Text.Json;

using ArchLucid.Contracts.Alerts.Delivery;
using ArchLucid.Contracts.Common;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Alerts.Delivery;

[Trait("Category", "Unit")]
public sealed class AlertRoutingCriteriaDeserializationTests
{
    private const string PopulatedCriteriaJson = """
        {
          "severities": ["High", "Critical"],
          "findingTypes": ["Security"],
          "tags": ["prod"]
        }
        """;

    [Fact]
    public void Deserialize_null_collection_properties_yields_empty_lists_not_null()
    {
        const string json = """
            {
              "severities": null,
              "findingTypes": null,
              "tags": null
            }
            """;

        AlertRoutingCriteria? criteria = Deserialize(json);

        criteria.Should().NotBeNull();
        criteria!.Severities.Should().NotBeNull().And.BeEmpty();
        criteria.FindingTypes.Should().NotBeNull().And.BeEmpty();
        criteria.Tags.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_omitted_payload_keeps_empty_lists()
    {
        AlertRoutingCriteria? criteria = Deserialize("{}");

        criteria.Should().NotBeNull();
        // Omitted members never call the init setters, so the empty field initializers remain.
        criteria!.Severities.Should().NotBeNull().And.BeEmpty();
        criteria.FindingTypes.Should().NotBeNull().And.BeEmpty();
        criteria.Tags.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_round_trips_populated_criteria()
    {
        AlertRoutingCriteria? criteria = Deserialize(PopulatedCriteriaJson);

        criteria.Should().NotBeNull();
        string roundTrip = JsonSerializer.Serialize(criteria, ContractJson.Default);
        AlertRoutingCriteria? restored = Deserialize(roundTrip);

        restored.Should().NotBeNull();
        restored!.Severities.Should().Equal("High", "Critical");
        restored.FindingTypes.Should().Equal("Security");
        restored.Tags.Should().Equal("prod");
    }

    private static AlertRoutingCriteria? Deserialize(string json)
    {
        return JsonSerializer.Deserialize<AlertRoutingCriteria>(json, ContractJson.Default);
    }
}

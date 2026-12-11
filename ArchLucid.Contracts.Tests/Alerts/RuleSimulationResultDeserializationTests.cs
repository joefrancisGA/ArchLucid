using System.Globalization;
using System.Text.Json;

using ArchLucid.Contracts.Alerts.Simulation;
using ArchLucid.Contracts.Common;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Alerts;

[Trait("Category", "Unit")]
public sealed class RuleSimulationResultDeserializationTests
{
    private const string PopulatedResultJson = """
        {
          "ruleKind": "composite",
          "simulatedUtc": "2026-12-11T18:00:00Z",
          "evaluatedRunCount": 4,
          "matchedCount": 2,
          "wouldCreateCount": 1,
          "wouldSuppressCount": 1,
          "summaryNotes": ["one match suppressed"],
          "outcomes": [
            {
              "runId": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
              "ruleMatched": true,
              "wouldCreateAlert": false,
              "wouldBeSuppressed": true,
              "title": "Disk pressure",
              "severity": "High",
              "description": "suppressed",
              "deduplicationKey": "disk",
              "suppressionReason": "window",
              "evaluationMode": "Composite",
              "notes": ["cooldown"]
            }
          ]
        }
        """;

    [Fact]
    public void Deserialize_null_list_properties_yields_empty_lists_not_null()
    {
        const string json = """
            {
              "ruleKind": "composite",
              "summaryNotes": null,
              "outcomes": null
            }
            """;

        RuleSimulationResult? result = Deserialize(json);

        result.Should().NotBeNull();
        result!.RuleKind.Should().Be("composite");
        result.SummaryNotes.Should().NotBeNull().And.BeEmpty();
        result.Outcomes.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_null_rule_kind_stays_null()
    {
        const string json = """
            {
              "ruleKind": null
            }
            """;

        RuleSimulationResult? result = Deserialize(json);

        result.Should().NotBeNull();
        // RuleKind has no coalesce setter, so a present JSON null stays null.
        result!.RuleKind.Should().BeNull();
    }

    [Fact]
    public void Deserialize_omitted_payload_keeps_construction_defaults()
    {
        RuleSimulationResult? result = Deserialize("{}");

        result.Should().NotBeNull();
        // Omitted members never call the setters, so the property initializers remain.
        result!.RuleKind.Should().BeNull();
        result.EvaluatedRunCount.Should().Be(0);
        result.MatchedCount.Should().Be(0);
        result.WouldCreateCount.Should().Be(0);
        result.WouldSuppressCount.Should().Be(0);
        result.SummaryNotes.Should().NotBeNull().And.BeEmpty();
        result.Outcomes.Should().NotBeNull().And.BeEmpty();
        result.SimulatedUtc.Kind.Should().Be(DateTimeKind.Utc);
        result.SimulatedUtc.Should().BeAfter(DateTime.UtcNow.AddMinutes(-1));
    }

    [Fact]
    public void Deserialize_round_trips_populated_result()
    {
        RuleSimulationResult? result = Deserialize(PopulatedResultJson);

        result.Should().NotBeNull();
        string roundTrip = JsonSerializer.Serialize(result, ContractJson.Default);
        RuleSimulationResult? restored = Deserialize(roundTrip);
        DateTime simulatedUtc = DateTime.Parse(
            "2026-12-11T18:00:00Z",
            CultureInfo.InvariantCulture,
            DateTimeStyles.RoundtripKind);

        restored.Should().NotBeNull();
        restored!.RuleKind.Should().Be("composite");
        restored.SimulatedUtc.Should().Be(simulatedUtc);
        restored.EvaluatedRunCount.Should().Be(4);
        restored.MatchedCount.Should().Be(2);
        restored.WouldCreateCount.Should().Be(1);
        restored.WouldSuppressCount.Should().Be(1);
        restored.SummaryNotes.Should().Equal("one match suppressed");
        restored.Outcomes.Should().ContainSingle();
        SimulatedAlertOutcome outcome = restored.Outcomes[0];
        outcome.RunId.Should().Be(Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"));
        outcome.ComparedToRunId.Should().BeNull();
        outcome.RuleMatched.Should().BeTrue();
        outcome.WouldCreateAlert.Should().BeFalse();
        outcome.WouldBeSuppressed.Should().BeTrue();
        outcome.Title.Should().Be("Disk pressure");
        outcome.Severity.Should().Be("High");
        outcome.Description.Should().Be("suppressed");
        outcome.DeduplicationKey.Should().Be("disk");
        outcome.SuppressionReason.Should().Be("window");
        outcome.EvaluationMode.Should().Be("Composite");
        outcome.Notes.Should().Equal("cooldown");
    }

    private static RuleSimulationResult? Deserialize(string json)
    {
        return JsonSerializer.Deserialize<RuleSimulationResult>(json, ContractJson.Default);
    }
}

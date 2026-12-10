using System.Text.Json;

using ArchLucid.Contracts.Alerts.Simulation;
using ArchLucid.Contracts.Common;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Alerts;

[Trait("Category", "Unit")]
public sealed class SimulatedAlertOutcomeDeserializationTests
{
    private static readonly Guid RunId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");

    private static readonly Guid ComparedToRunId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");

    private const string PopulatedJson = """
        {
          "runId": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
          "comparedToRunId": "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb",
          "ruleMatched": true,
          "wouldCreateAlert": false,
          "wouldBeSuppressed": true,
          "title": "Threshold crossed",
          "severity": "High",
          "description": "Matched the composite predicate",
          "deduplicationKey": "run:threshold",
          "suppressionReason": "open-alert",
          "evaluationMode": "Composite",
          "notes": [
            "matched",
            "suppressed"
          ]
        }
        """;

    [Fact]
    public void Deserialize_null_notes_yields_empty_list_not_null()
    {
        const string json = """
            {
              "notes": null
            }
            """;

        SimulatedAlertOutcome? result =
            JsonSerializer.Deserialize<SimulatedAlertOutcome>(json, ContractJson.Default);

        result.Should().NotBeNull();
        result!.Notes.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_omitted_payload_uses_null_text_and_empty_notes()
    {
        const string json = "{}";

        SimulatedAlertOutcome? result =
            JsonSerializer.Deserialize<SimulatedAlertOutcome>(json, ContractJson.Default);

        result.Should().NotBeNull();
        result!.RunId.Should().BeNull();
        result.ComparedToRunId.Should().BeNull();
        result.RuleMatched.Should().BeFalse();
        result.WouldCreateAlert.Should().BeFalse();
        result.WouldBeSuppressed.Should().BeFalse();
        // Text fields are initialized to null, so an omitted payload does not invent labels.
        result.Title.Should().BeNull();
        result.Severity.Should().BeNull();
        result.Description.Should().BeNull();
        result.DeduplicationKey.Should().BeNull();
        result.SuppressionReason.Should().BeNull();
        result.EvaluationMode.Should().BeNull();
        result.Notes.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_preserves_outcome_flags_and_note_order()
    {
        SimulatedAlertOutcome? result =
            JsonSerializer.Deserialize<SimulatedAlertOutcome>(PopulatedJson, ContractJson.Default);

        result.Should().NotBeNull();
        result!.RunId.Should().Be(RunId);
        result.ComparedToRunId.Should().Be(ComparedToRunId);
        result.RuleMatched.Should().BeTrue();
        result.WouldCreateAlert.Should().BeFalse();
        result.WouldBeSuppressed.Should().BeTrue();
        result.Title.Should().Be("Threshold crossed");
        result.Severity.Should().Be("High");
        result.Description.Should().Be("Matched the composite predicate");
        result.DeduplicationKey.Should().Be("run:threshold");
        result.SuppressionReason.Should().Be("open-alert");
        result.EvaluationMode.Should().Be("Composite");
        result.Notes.Should().Equal("matched", "suppressed");
    }

    [Fact]
    public void Deserialize_round_trips_outcome_flags_and_notes()
    {
        SimulatedAlertOutcome? result =
            JsonSerializer.Deserialize<SimulatedAlertOutcome>(PopulatedJson, ContractJson.Default);

        result.Should().NotBeNull();
        string roundTrip = JsonSerializer.Serialize(result, ContractJson.Default);
        SimulatedAlertOutcome? restored =
            JsonSerializer.Deserialize<SimulatedAlertOutcome>(roundTrip, ContractJson.Default);

        restored.Should().NotBeNull();
        restored!.RunId.Should().Be(result!.RunId);
        restored.ComparedToRunId.Should().Be(result.ComparedToRunId);
        restored.RuleMatched.Should().Be(result.RuleMatched);
        restored.WouldCreateAlert.Should().Be(result.WouldCreateAlert);
        restored.WouldBeSuppressed.Should().Be(result.WouldBeSuppressed);
        restored.Title.Should().Be(result.Title);
        restored.Severity.Should().Be(result.Severity);
        restored.DeduplicationKey.Should().Be(result.DeduplicationKey);
        restored.SuppressionReason.Should().Be(result.SuppressionReason);
        restored.EvaluationMode.Should().Be(result.EvaluationMode);
        restored.Notes.Should().Equal(result.Notes);
    }
}

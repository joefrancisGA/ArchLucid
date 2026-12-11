using System.Globalization;
using System.Text.Json;

using ArchLucid.Contracts.Alerts.Tuning;
using ArchLucid.Contracts.Common;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Alerts;

[Trait("Category", "Unit")]
public sealed class ThresholdRecommendationResultDeserializationTests
{
    private const string PopulatedResultJson = """
        {
          "evaluatedUtc": "2026-12-11T20:00:00Z",
          "ruleKind": "composite",
          "tunedMetricType": "noise",
          "summaryNotes": ["best is 1.5"],
          "candidates": [
            {
              "candidate": {
                "thresholdValue": 1.5,
                "label": "tight"
              }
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
              "tunedMetricType": "noise",
              "summaryNotes": null,
              "candidates": null
            }
            """;

        ThresholdRecommendationResult? result = Deserialize(json);

        result.Should().NotBeNull();
        result!.RuleKind.Should().Be("composite");
        result.TunedMetricType.Should().Be("noise");
        result.SummaryNotes.Should().NotBeNull().And.BeEmpty();
        result.Candidates.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_null_strings_and_recommended_candidate_stay_null()
    {
        const string json = """
            {
              "ruleKind": null,
              "tunedMetricType": null,
              "recommendedCandidate": null
            }
            """;

        ThresholdRecommendationResult? result = Deserialize(json);

        result.Should().NotBeNull();
        // These members have no coalesce setter, so a present JSON null stays null.
        result!.RuleKind.Should().BeNull();
        result.TunedMetricType.Should().BeNull();
        result.RecommendedCandidate.Should().BeNull();
    }

    [Fact]
    public void Deserialize_omitted_payload_keeps_construction_defaults()
    {
        ThresholdRecommendationResult? result = Deserialize("{}");

        result.Should().NotBeNull();
        // EvaluatedUtc has no initializer, so an omitted value stays DateTime's default.
        result!.EvaluatedUtc.Should().Be(default);
        result.EvaluatedUtc.Kind.Should().Be(DateTimeKind.Unspecified);
        result.RuleKind.Should().BeNull();
        result.TunedMetricType.Should().BeNull();
        result.RecommendedCandidate.Should().BeNull();
        result.SummaryNotes.Should().NotBeNull().And.BeEmpty();
        result.Candidates.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_round_trips_populated_result()
    {
        ThresholdRecommendationResult? result = Deserialize(PopulatedResultJson);

        result.Should().NotBeNull();
        string roundTrip = JsonSerializer.Serialize(result, ContractJson.Default);
        ThresholdRecommendationResult? restored = Deserialize(roundTrip);
        DateTime evaluatedUtc = DateTime.Parse(
            "2026-12-11T20:00:00Z",
            CultureInfo.InvariantCulture,
            DateTimeStyles.RoundtripKind);

        restored.Should().NotBeNull();
        restored!.EvaluatedUtc.Should().Be(evaluatedUtc);
        restored.RuleKind.Should().Be("composite");
        restored.TunedMetricType.Should().Be("noise");
        restored.RecommendedCandidate.Should().BeNull();
        restored.SummaryNotes.Should().Equal("best is 1.5");
        restored.Candidates.Should().ContainSingle();
        ThresholdCandidateEvaluation evaluation = restored.Candidates[0];
        evaluation.Candidate.Should().NotBeNull();
        evaluation.Candidate.ThresholdValue.Should().Be(1.5m);
        evaluation.Candidate.Label.Should().Be("tight");
        evaluation.SimulationResult.Should().BeNull();
        evaluation.ScoreBreakdown.Should().BeNull();
    }

    private static ThresholdRecommendationResult? Deserialize(string json)
    {
        return JsonSerializer.Deserialize<ThresholdRecommendationResult>(json, ContractJson.Default);
    }
}

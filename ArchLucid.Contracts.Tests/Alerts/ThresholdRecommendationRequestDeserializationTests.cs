using System.Text.Json;

using ArchLucid.Contracts.Advisory.Scheduling;
using ArchLucid.Contracts.Alerts.Tuning;
using ArchLucid.Contracts.Common;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Alerts;

[Trait("Category", "Unit")]
public sealed class ThresholdRecommendationRequestDeserializationTests
{
    private const string PopulatedRequestJson = """
        {
          "ruleKind": "simple",
          "tunedMetricType": "noise",
          "candidateThresholds": [1.5, 2, 3.25],
          "recentRunCount": 20,
          "targetCreatedAlertCountMin": 2,
          "targetCreatedAlertCountMax": 8,
          "runProjectSlug": "payments"
        }
        """;

    [Fact]
    public void Deserialize_null_candidate_thresholds_yields_empty_list_not_null()
    {
        const string json = """
            {
              "ruleKind": "simple",
              "tunedMetricType": "noise",
              "candidateThresholds": null
            }
            """;

        ThresholdRecommendationRequest? result = Deserialize(json);

        result.Should().NotBeNull();
        result!.RuleKind.Should().Be("simple");
        result.TunedMetricType.Should().Be("noise");
        result.CandidateThresholds.Should().NotBeNull().And.BeEmpty();
        result.BaseSimpleRule.Should().BeNull();
        result.BaseCompositeRule.Should().BeNull();
    }

    [Fact]
    public void Deserialize_null_strings_and_nested_rules_stay_null()
    {
        const string json = """
            {
              "ruleKind": null,
              "tunedMetricType": null,
              "runProjectSlug": null,
              "baseSimpleRule": null,
              "baseCompositeRule": null
            }
            """;

        ThresholdRecommendationRequest? result = Deserialize(json);

        result.Should().NotBeNull();
        // These strings have no coalesce setter, so a present JSON null stays null.
        result!.RuleKind.Should().BeNull();
        result.TunedMetricType.Should().BeNull();
        result.RunProjectSlug.Should().BeNull();
        result.BaseSimpleRule.Should().BeNull();
        result.BaseCompositeRule.Should().BeNull();
    }

    [Fact]
    public void Deserialize_omitted_payload_keeps_construction_defaults()
    {
        ThresholdRecommendationRequest? result = Deserialize("{}");

        result.Should().NotBeNull();
        // Omitted members never call the setters, so the property initializers remain.
        result!.RuleKind.Should().BeNull();
        result.TunedMetricType.Should().BeNull();
        result.CandidateThresholds.Should().NotBeNull().And.BeEmpty();
        result.RecentRunCount.Should().Be(10);
        result.TargetCreatedAlertCountMin.Should().Be(1);
        result.TargetCreatedAlertCountMax.Should().Be(5);
        result.RunProjectSlug.Should().Be(AdvisoryScanSchedule.DefaultProjectSlug);
        result.BaseSimpleRule.Should().BeNull();
        result.BaseCompositeRule.Should().BeNull();
    }

    [Fact]
    public void Deserialize_round_trips_populated_request()
    {
        ThresholdRecommendationRequest? result = Deserialize(PopulatedRequestJson);

        result.Should().NotBeNull();
        string roundTrip = JsonSerializer.Serialize(result, ContractJson.Default);
        ThresholdRecommendationRequest? restored = Deserialize(roundTrip);

        restored.Should().NotBeNull();
        restored!.RuleKind.Should().Be("simple");
        restored.TunedMetricType.Should().Be("noise");
        restored.CandidateThresholds.Should().Equal(1.5m, 2m, 3.25m);
        restored.RecentRunCount.Should().Be(20);
        restored.TargetCreatedAlertCountMin.Should().Be(2);
        restored.TargetCreatedAlertCountMax.Should().Be(8);
        restored.RunProjectSlug.Should().Be("payments");
        restored.BaseSimpleRule.Should().BeNull();
        restored.BaseCompositeRule.Should().BeNull();
    }

    private static ThresholdRecommendationRequest? Deserialize(string json)
    {
        return JsonSerializer.Deserialize<ThresholdRecommendationRequest>(json, ContractJson.Default);
    }
}

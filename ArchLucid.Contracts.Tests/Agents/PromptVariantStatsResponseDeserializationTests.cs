using System.Text.Json;

using ArchLucid.Contracts.Agents;
using ArchLucid.Contracts.Common;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Agents;

[Trait("Category", "Unit")]
public sealed class PromptVariantStatsResponseDeserializationTests
{
    private const string PopulatedResponseJson = """
        {
          "promptTemplateName": "review-summary",
          "variants": [
            {
              "variantKey": "control",
              "sampleCount": 12,
              "meanSemanticScore": 0.5,
              "medianSemanticScore": 0.25,
              "qualityGatePassRate": 1
            }
          ]
        }
        """;

    [Fact]
    public void Deserialize_null_variants_yields_empty_list_not_null()
    {
        const string json = """
            {
              "promptTemplateName": "review-summary",
              "variants": null
            }
            """;

        PromptVariantStatsResponse? response = Deserialize(json);

        response.Should().NotBeNull();
        response!.Variants.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_omitted_prompt_template_name_throws()
    {
        const string json = """
            {
              "variants": []
            }
            """;

        Action act = () => Deserialize(json);

        // PromptTemplateName is required. An omitted member fails instead of becoming null.
        act.Should().Throw<JsonException>();
    }

    [Fact]
    public void Deserialize_omitted_variants_throws()
    {
        const string json = """
            {
              "promptTemplateName": "review-summary"
            }
            """;

        Action act = () => Deserialize(json);

        // Variants is required. The empty field initializer is not a substitute for a missing member.
        act.Should().Throw<JsonException>();
    }

    [Fact]
    public void Deserialize_empty_variant_item_throws()
    {
        const string json = """
            {
              "promptTemplateName": "review-summary",
              "variants": [ {} ]
            }
            """;

        Action act = () => Deserialize(json);

        act.Should().Throw<JsonException>();
    }

    [Fact]
    public void Deserialize_omitted_variant_metrics_stay_zero()
    {
        const string json = """
            {
              "promptTemplateName": "review-summary",
              "variants": [
                {
                  "variantKey": "control"
                }
              ]
            }
            """;

        PromptVariantStatsResponse? response = Deserialize(json);

        response.Should().NotBeNull();
        response!.PromptTemplateName.Should().Be("review-summary");
        response.Variants.Should().ContainSingle();
        PromptVariantStatsItem item = response.Variants[0];
        item.VariantKey.Should().Be("control");
        item.SampleCount.Should().Be(0);
        item.MeanSemanticScore.Should().Be(0);
        item.MedianSemanticScore.Should().Be(0);
        item.QualityGatePassRate.Should().Be(0);
    }

    [Fact]
    public void Deserialize_round_trips_populated_response()
    {
        PromptVariantStatsResponse? response = Deserialize(PopulatedResponseJson);

        response.Should().NotBeNull();
        string roundTrip = JsonSerializer.Serialize(response, ContractJson.Default);
        PromptVariantStatsResponse? restored = Deserialize(roundTrip);

        restored.Should().NotBeNull();
        restored!.PromptTemplateName.Should().Be("review-summary");
        restored.Variants.Should().ContainSingle();
        PromptVariantStatsItem item = restored.Variants[0];
        item.VariantKey.Should().Be("control");
        item.SampleCount.Should().Be(12);
        item.MeanSemanticScore.Should().Be(0.5);
        item.MedianSemanticScore.Should().Be(0.25);
        item.QualityGatePassRate.Should().Be(1);
    }

    private static PromptVariantStatsResponse? Deserialize(string json)
    {
        return JsonSerializer.Deserialize<PromptVariantStatsResponse>(json, ContractJson.Default);
    }
}

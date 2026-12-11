using System.Text.Json;

using ArchLucid.Contracts.Advisory.Models;
using ArchLucid.Contracts.Common;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Advisory;

[Trait("Category", "Unit")]
public sealed class ImprovementRecommendationDeserializationTests
{
    private static readonly Guid RecommendationId = Guid.Parse("44444444-4444-4444-4444-444444444444");

    private const string PopulatedRecommendationJson = """
        {
          "recommendationId": "44444444-4444-4444-4444-444444444444",
          "title": "Tighten the gate",
          "category": "Quality",
          "rationale": "Rejects are low",
          "suggestedAction": "Raise the floor",
          "expectedImpact": "Fewer weak drafts",
          "urgency": "High",
          "priorityScore": 8,
          "supportingFindingIds": ["finding-1"],
          "supportingDecisionIds": ["decision-1"],
          "supportingArtifactIds": ["artifact-1"]
        }
        """;

    [Fact]
    public void Deserialize_null_supporting_id_lists_yields_empty_lists_not_null()
    {
        const string json = """
            {
              "supportingFindingIds": null,
              "supportingDecisionIds": null,
              "supportingArtifactIds": null
            }
            """;

        ImprovementRecommendation? result =
            JsonSerializer.Deserialize<ImprovementRecommendation>(json, ContractJson.Default);

        result.Should().NotBeNull();
        result!.SupportingFindingIds.Should().NotBeNull().And.BeEmpty();
        result.SupportingDecisionIds.Should().NotBeNull().And.BeEmpty();
        result.SupportingArtifactIds.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_omitted_recommendation_keeps_initializer_defaults()
    {
        const string json = "{}";

        ImprovementRecommendation? first =
            JsonSerializer.Deserialize<ImprovementRecommendation>(json, ContractJson.Default);
        ImprovementRecommendation? second =
            JsonSerializer.Deserialize<ImprovementRecommendation>(json, ContractJson.Default);

        first.Should().NotBeNull();
        second.Should().NotBeNull();
        // Omitted properties never call setters. RecommendationId is a fresh Guid from the field initializer.
        first!.RecommendationId.Should().NotBe(Guid.Empty);
        second!.RecommendationId.Should().NotBe(Guid.Empty);
        first.RecommendationId.Should().NotBe(second.RecommendationId);
        first.Title.Should().BeNull();
        first.Category.Should().BeNull();
        first.Rationale.Should().BeNull();
        first.SuggestedAction.Should().BeNull();
        first.ExpectedImpact.Should().BeNull();
        first.Urgency.Should().Be("Medium");
        first.PriorityScore.Should().Be(0);
        first.SupportingFindingIds.Should().NotBeNull().And.BeEmpty();
        first.SupportingDecisionIds.Should().NotBeNull().And.BeEmpty();
        first.SupportingArtifactIds.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_round_trips_populated_recommendation()
    {
        ImprovementRecommendation? result =
            JsonSerializer.Deserialize<ImprovementRecommendation>(PopulatedRecommendationJson, ContractJson.Default);

        result.Should().NotBeNull();
        string roundTrip = JsonSerializer.Serialize(result, ContractJson.Default);
        ImprovementRecommendation? restored =
            JsonSerializer.Deserialize<ImprovementRecommendation>(roundTrip, ContractJson.Default);

        restored.Should().NotBeNull();
        restored!.RecommendationId.Should().Be(RecommendationId);
        restored.Title.Should().Be("Tighten the gate");
        restored.Category.Should().Be("Quality");
        restored.Rationale.Should().Be("Rejects are low");
        restored.SuggestedAction.Should().Be("Raise the floor");
        restored.ExpectedImpact.Should().Be("Fewer weak drafts");
        restored.Urgency.Should().Be("High");
        restored.PriorityScore.Should().Be(8);
        restored.SupportingFindingIds.Should().Equal("finding-1");
        restored.SupportingDecisionIds.Should().Equal("decision-1");
        restored.SupportingArtifactIds.Should().Equal("artifact-1");
    }
}

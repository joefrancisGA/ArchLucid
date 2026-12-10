using System.Text.Json;

using ArchLucid.Contracts.Alerts.Tuning;
using ArchLucid.Contracts.Common;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Alerts;

[Trait("Category", "Unit")]
public sealed class NoiseScoreBreakdownDeserializationTests
{
    private const string PopulatedJson = """
        {
          "coverageScore": 0.5,
          "noisePenalty": 0.25,
          "suppressionPenalty": 0.125,
          "densityPenalty": 1,
          "finalScore": 0.75,
          "notes": [
            "coverage-thin",
            "density-high"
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

        NoiseScoreBreakdown? result =
            JsonSerializer.Deserialize<NoiseScoreBreakdown>(json, ContractJson.Default);

        result.Should().NotBeNull();
        result!.Notes.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_omitted_payload_uses_zero_scores_and_empty_notes()
    {
        const string json = "{}";

        NoiseScoreBreakdown? result =
            JsonSerializer.Deserialize<NoiseScoreBreakdown>(json, ContractJson.Default);

        result.Should().NotBeNull();
        result!.CoverageScore.Should().Be(0);
        result.NoisePenalty.Should().Be(0);
        result.SuppressionPenalty.Should().Be(0);
        result.DensityPenalty.Should().Be(0);
        result.FinalScore.Should().Be(0);
        result.Notes.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_preserves_scores_and_note_order()
    {
        NoiseScoreBreakdown? result =
            JsonSerializer.Deserialize<NoiseScoreBreakdown>(PopulatedJson, ContractJson.Default);

        result.Should().NotBeNull();
        result!.CoverageScore.Should().Be(0.5);
        result.NoisePenalty.Should().Be(0.25);
        result.SuppressionPenalty.Should().Be(0.125);
        result.DensityPenalty.Should().Be(1);
        result.FinalScore.Should().Be(0.75);
        result.Notes.Should().Equal("coverage-thin", "density-high");
    }

    [Fact]
    public void Deserialize_round_trips_scores_and_notes()
    {
        NoiseScoreBreakdown? result =
            JsonSerializer.Deserialize<NoiseScoreBreakdown>(PopulatedJson, ContractJson.Default);

        result.Should().NotBeNull();
        string roundTrip = JsonSerializer.Serialize(result, ContractJson.Default);
        NoiseScoreBreakdown? restored =
            JsonSerializer.Deserialize<NoiseScoreBreakdown>(roundTrip, ContractJson.Default);

        restored.Should().NotBeNull();
        restored!.CoverageScore.Should().Be(result!.CoverageScore);
        restored.NoisePenalty.Should().Be(result.NoisePenalty);
        restored.SuppressionPenalty.Should().Be(result.SuppressionPenalty);
        restored.DensityPenalty.Should().Be(result.DensityPenalty);
        restored.FinalScore.Should().Be(result.FinalScore);
        restored.Notes.Should().Equal(result.Notes);
    }
}

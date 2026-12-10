using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Evolution;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Evolution;

[Trait("Category", "Unit")]
public sealed class EvaluationScoreDeserializationTests
{
    [Fact]
    public void Deserialize_null_regression_signals_yields_empty_list_not_null()
    {
        const string json = """
            {
              "regressionSignals": null
            }
            """;

        EvaluationScore? score =
            JsonSerializer.Deserialize<EvaluationScore>(json, ContractJson.Default);

        score.Should().NotBeNull();
        score!.RegressionSignals.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_omitted_signals_and_scores_stay_empty_and_null()
    {
        const string json = "{}";

        EvaluationScore? score =
            JsonSerializer.Deserialize<EvaluationScore>(json, ContractJson.Default);

        score.Should().NotBeNull();
        score!.RegressionSignals.Should().NotBeNull().And.BeEmpty();
        score.SimulationScore.Should().BeNull();
        score.DeterminismScore.Should().BeNull();
        score.RegressionRiskScore.Should().BeNull();
        score.ImprovementDelta.Should().BeNull();
        score.ConfidenceScore.Should().BeNull();
    }

    [Fact]
    public void Deserialize_preserves_scores_and_signal_order()
    {
        const string json = """
            {
              "simulationScore": 0.82,
              "determinismScore": 1,
              "regressionRiskScore": 0.15,
              "improvementDelta": -0.25,
              "confidenceScore": 0.6,
              "regressionSignals": [
                "manifest-missing",
                "structure-removed"
              ]
            }
            """;

        EvaluationScore? score =
            JsonSerializer.Deserialize<EvaluationScore>(json, ContractJson.Default);

        score.Should().NotBeNull();
        score!.SimulationScore.Should().Be(0.82);
        score.DeterminismScore.Should().Be(1);
        score.RegressionRiskScore.Should().Be(0.15);
        score.ImprovementDelta.Should().Be(-0.25);
        score.ConfidenceScore.Should().Be(0.6);
        score.RegressionSignals.Should().Equal("manifest-missing", "structure-removed");
    }

    [Fact]
    public void Deserialize_round_trips_scores_and_signals()
    {
        const string json = """
            {
              "simulationScore": 0.82,
              "determinismScore": 1,
              "regressionRiskScore": 0.15,
              "improvementDelta": -0.25,
              "confidenceScore": 0.6,
              "regressionSignals": [
                "manifest-missing",
                "structure-removed"
              ]
            }
            """;

        EvaluationScore? score =
            JsonSerializer.Deserialize<EvaluationScore>(json, ContractJson.Default);

        score.Should().NotBeNull();
        string roundTrip = JsonSerializer.Serialize(score, ContractJson.Default);
        EvaluationScore? restored =
            JsonSerializer.Deserialize<EvaluationScore>(roundTrip, ContractJson.Default);

        restored.Should().NotBeNull();
        restored!.SimulationScore.Should().Be(score!.SimulationScore);
        restored.DeterminismScore.Should().Be(score.DeterminismScore);
        restored.RegressionRiskScore.Should().Be(score.RegressionRiskScore);
        restored.ImprovementDelta.Should().Be(score.ImprovementDelta);
        restored.ConfidenceScore.Should().Be(score.ConfidenceScore);
        restored.RegressionSignals.Should().Equal(score.RegressionSignals);
    }
}

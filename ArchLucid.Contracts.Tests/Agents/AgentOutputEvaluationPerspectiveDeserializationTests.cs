using System.Globalization;
using System.Text.Json;

using ArchLucid.Contracts.Agents;
using ArchLucid.Contracts.Common;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Agents;

[Trait("Category", "Unit")]
public sealed class AgentOutputEvaluationPerspectiveDeserializationTests
{
    private static readonly DateTimeOffset EffectiveFromUtc = ParseUtc("2026-03-01T12:00:00Z");

    private const string PopulatedPerspectiveJson = """
        {
          "authority": "advisoryCurrent",
          "gateDefinition": {
            "definitionVersion": "v1",
            "contentHashSha256": "abc",
            "mode": "PilotStrict",
            "effectiveFromUtc": "2026-03-01T12:00:00Z",
            "deprecatedReason": "superseded"
          },
          "scores": [
            {
              "traceId": "trace-1",
              "agentType": "critic",
              "structuralCompletenessRatio": 0.5,
              "isJsonParseFailure": false,
              "missingKeys": ["claim"],
              "blobUploadFailed": true,
              "qualityWarning": true,
              "qualityGateOutcome": "Rejected",
              "qualityGateDefinitionContentHashSha256": "abc",
              "recordedRejectReasonCategory": "schema",
              "recordedTriageScenarioId": "scenario-1"
            }
          ],
          "tracesSkippedCount": 2,
          "averageStructuralCompletenessRatio": 0.5,
          "averageSemanticScore": 0.25,
          "aggregateQualityGateOutcome": "Warned"
        }
        """;

    [Fact]
    public void Deserialize_null_scores_yields_empty_list_not_null()
    {
        const string json = """
            {
              "authority": "recorded",
              "scores": null
            }
            """;

        AgentOutputEvaluationPerspective? result = Deserialize(json);

        result.Should().NotBeNull();
        result!.Scores.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_omitted_authority_throws()
    {
        Action act = () => Deserialize("{}");

        // Authority is required. An omitted member fails deserialization instead of becoming null.
        act.Should().Throw<JsonException>();
    }

    [Fact]
    public void Deserialize_empty_gate_definition_throws()
    {
        const string json = """
            {
              "authority": "recorded",
              "gateDefinition": {}
            }
            """;

        Action act = () => Deserialize(json);

        act.Should().Throw<JsonException>();
    }

    [Fact]
    public void Deserialize_omitted_optional_members_keep_initializer_defaults()
    {
        const string json = """
            {
              "authority": "recorded"
            }
            """;

        AgentOutputEvaluationPerspective? result = Deserialize(json);

        result.Should().NotBeNull();
        result!.Authority.Should().Be("recorded");
        result.GateDefinition.Should().BeNull();
        // An omitted property never calls the init setter, so the empty field initializer remains.
        result.Scores.Should().NotBeNull().And.BeEmpty();
        result.TracesSkippedCount.Should().Be(0);
        result.AverageStructuralCompletenessRatio.Should().BeNull();
        result.AverageSemanticScore.Should().BeNull();
        result.AggregateQualityGateOutcome.Should().BeNull();
    }

    [Fact]
    public void Deserialize_round_trips_populated_perspective()
    {
        AgentOutputEvaluationPerspective? result = Deserialize(PopulatedPerspectiveJson);

        result.Should().NotBeNull();
        string roundTrip = JsonSerializer.Serialize(result, ContractJson.Default);
        AgentOutputEvaluationPerspective? restored = Deserialize(roundTrip);

        restored.Should().NotBeNull();
        restored!.Authority.Should().Be("advisoryCurrent");
        restored.TracesSkippedCount.Should().Be(2);
        restored.AverageStructuralCompletenessRatio.Should().Be(0.5);
        restored.AverageSemanticScore.Should().Be(0.25);
        restored.AggregateQualityGateOutcome.Should().Be(AgentOutputQualityGateOutcome.Warned);

        QualityGateDefinitionSnapshotDto? gate = restored.GateDefinition;
        gate.Should().NotBeNull();
        gate!.DefinitionVersion.Should().Be("v1");
        gate.ContentHashSha256.Should().Be("abc");
        gate.Mode.Should().Be("PilotStrict");
        gate.EffectiveFromUtc.Should().Be(EffectiveFromUtc);
        gate.DeprecatedReason.Should().Be("superseded");

        restored.Scores.Should().ContainSingle();
        AgentOutputEvaluationScore score = restored.Scores[0];
        score.TraceId.Should().Be("trace-1");
        // The agent-type converter writes the dispatch key, not the enum name.
        score.AgentType.Should().Be(AgentType.Critic);
        score.StructuralCompletenessRatio.Should().Be(0.5);
        score.IsJsonParseFailure.Should().BeFalse();
        score.MissingKeys.Should().Equal("claim");
        score.Semantic.Should().BeNull();
        score.BlobUploadFailed.Should().BeTrue();
        score.QualityWarning.Should().BeTrue();
        score.QualityGateOutcome.Should().Be(AgentOutputQualityGateOutcome.Rejected);
        score.QualityGateDefinitionContentHashSha256.Should().Be("abc");
        score.RecordedRejectReasonCategory.Should().Be("schema");
        score.RecordedTriageScenarioId.Should().Be("scenario-1");
    }

    private static AgentOutputEvaluationPerspective? Deserialize(string json)
    {
        return JsonSerializer.Deserialize<AgentOutputEvaluationPerspective>(json, ContractJson.Default);
    }

    private static DateTimeOffset ParseUtc(string value)
    {
        return DateTimeOffset.Parse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
    }
}

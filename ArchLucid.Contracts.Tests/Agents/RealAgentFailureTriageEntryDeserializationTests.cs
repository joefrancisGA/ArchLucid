using System.Text.Json;

using ArchLucid.Contracts.Agents;
using ArchLucid.Contracts.Common;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Agents;

[Trait("Category", "Unit")]
public sealed class RealAgentFailureTriageEntryDeserializationTests
{
    private const string PopulatedEntryJson = """
        {
          "scenarioId": "timeout",
          "title": "Agent timed out",
          "failureClasses": [ "timeout" ],
          "operatorNextSteps": [ "Retry the run" ],
          "relatedDocPaths": [ "docs/agents/timeout.md" ]
        }
        """;

    [Fact]
    public void Deserialize_null_list_properties_yields_empty_lists_not_null()
    {
        const string json = """
            {
              "scenarioId": "timeout",
              "title": "Agent timed out",
              "failureClasses": null,
              "operatorNextSteps": null,
              "relatedDocPaths": null
            }
            """;

        RealAgentFailureTriageEntry? entry = Deserialize(json);

        entry.Should().NotBeNull();
        entry!.ScenarioId.Should().Be("timeout");
        entry.Title.Should().Be("Agent timed out");
        entry.FailureClasses.Should().NotBeNull().And.BeEmpty();
        entry.OperatorNextSteps.Should().NotBeNull().And.BeEmpty();
        entry.RelatedDocPaths.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_omitted_scenario_id_throws()
    {
        const string json = """
            {
              "title": "Agent timed out",
              "failureClasses": [],
              "operatorNextSteps": [],
              "relatedDocPaths": []
            }
            """;

        Action act = () => Deserialize(json);

        // ScenarioId is required. An omitted member fails instead of becoming null.
        act.Should().Throw<JsonException>();
    }

    [Fact]
    public void Deserialize_omitted_title_throws()
    {
        const string json = """
            {
              "scenarioId": "timeout",
              "failureClasses": [],
              "operatorNextSteps": [],
              "relatedDocPaths": []
            }
            """;

        Action act = () => Deserialize(json);

        // Title is required. An omitted member fails instead of becoming null.
        act.Should().Throw<JsonException>();
    }

    [Fact]
    public void Deserialize_null_required_strings_stay_null()
    {
        const string json = """
            {
              "scenarioId": null,
              "title": null,
              "failureClasses": [],
              "operatorNextSteps": [],
              "relatedDocPaths": []
            }
            """;

        RealAgentFailureTriageEntry? entry = Deserialize(json);

        entry.Should().NotBeNull();
        // required only demands the member be present. This type does not coalesce a JSON null string.
        entry!.ScenarioId.Should().BeNull();
        entry.Title.Should().BeNull();
    }

    [Fact]
    public void Deserialize_omitted_failure_classes_throws()
    {
        const string json = """
            {
              "scenarioId": "timeout",
              "title": "Agent timed out",
              "operatorNextSteps": [],
              "relatedDocPaths": []
            }
            """;

        Action act = () => Deserialize(json);

        // FailureClasses is required. The empty field initializer is not a substitute for a missing member.
        act.Should().Throw<JsonException>();
    }

    [Fact]
    public void Deserialize_omitted_operator_next_steps_throws()
    {
        const string json = """
            {
              "scenarioId": "timeout",
              "title": "Agent timed out",
              "failureClasses": [],
              "relatedDocPaths": []
            }
            """;

        Action act = () => Deserialize(json);

        // OperatorNextSteps is required. The empty field initializer is not a substitute for a missing member.
        act.Should().Throw<JsonException>();
    }

    [Fact]
    public void Deserialize_omitted_related_doc_paths_throws()
    {
        const string json = """
            {
              "scenarioId": "timeout",
              "title": "Agent timed out",
              "failureClasses": [],
              "operatorNextSteps": []
            }
            """;

        Action act = () => Deserialize(json);

        // RelatedDocPaths is required. The empty field initializer is not a substitute for a missing member.
        act.Should().Throw<JsonException>();
    }

    [Fact]
    public void Deserialize_empty_object_throws()
    {
        Action act = () => Deserialize("{}");

        act.Should().Throw<JsonException>();
    }

    [Fact]
    public void Deserialize_round_trips_populated_entry()
    {
        RealAgentFailureTriageEntry? entry = Deserialize(PopulatedEntryJson);

        entry.Should().NotBeNull();
        string roundTrip = JsonSerializer.Serialize(entry, ContractJson.Default);
        RealAgentFailureTriageEntry? restored = Deserialize(roundTrip);

        restored.Should().NotBeNull();
        restored!.ScenarioId.Should().Be("timeout");
        restored.Title.Should().Be("Agent timed out");
        restored.FailureClasses.Should().Equal("timeout");
        restored.OperatorNextSteps.Should().Equal("Retry the run");
        restored.RelatedDocPaths.Should().Equal("docs/agents/timeout.md");
    }

    private static RealAgentFailureTriageEntry? Deserialize(string json)
    {
        return JsonSerializer.Deserialize<RealAgentFailureTriageEntry>(json, ContractJson.Default);
    }
}

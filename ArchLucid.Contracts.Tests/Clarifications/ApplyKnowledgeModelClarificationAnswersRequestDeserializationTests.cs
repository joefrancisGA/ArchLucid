using System.Text.Json;

using ArchLucid.Contracts.Clarifications;
using ArchLucid.Contracts.Common;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Clarifications;

[Trait("Category", "Unit")]
public sealed class ApplyKnowledgeModelClarificationAnswersRequestDeserializationTests
{
    private const string PopulatedJson = """
        {
          "answers": {
            "scope": "workspace",
            "owner": "platform"
          }
        }
        """;

    [Fact]
    public void Deserialize_null_answers_yields_empty_dictionary_not_null()
    {
        const string json = """
            {
              "answers": null
            }
            """;

        ApplyKnowledgeModelClarificationAnswersRequest? result =
            JsonSerializer.Deserialize<ApplyKnowledgeModelClarificationAnswersRequest>(json, ContractJson.Default);

        result.Should().NotBeNull();
        result!.Answers.Should().NotBeNull().And.BeEmpty();
        // The null setter rebuilds an ordinal dictionary, so key case stays distinct.
        result.Answers["Key"] = "one";
        result.Answers["key"] = "two";
        result.Answers.Should().HaveCount(2);
    }

    [Fact]
    public void Deserialize_omitted_answers_yields_empty_dictionary_not_null()
    {
        const string json = "{}";

        ApplyKnowledgeModelClarificationAnswersRequest? result =
            JsonSerializer.Deserialize<ApplyKnowledgeModelClarificationAnswersRequest>(
                json,
                ContractJson.Default);

        result.Should().NotBeNull();
        result!.Answers.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_preserves_answer_keys_and_values()
    {
        ApplyKnowledgeModelClarificationAnswersRequest? result =
            JsonSerializer.Deserialize<ApplyKnowledgeModelClarificationAnswersRequest>(
                PopulatedJson,
                ContractJson.Default);

        result.Should().NotBeNull();
        result!.Answers.Should().HaveCount(2);
        result.Answers["scope"].Should().Be("workspace");
        result.Answers["owner"].Should().Be("platform");
    }

    [Fact]
    public void Deserialize_round_trips_answers()
    {
        ApplyKnowledgeModelClarificationAnswersRequest? result =
            JsonSerializer.Deserialize<ApplyKnowledgeModelClarificationAnswersRequest>(
                PopulatedJson,
                ContractJson.Default);

        result.Should().NotBeNull();
        string roundTrip = JsonSerializer.Serialize(result, ContractJson.Default);
        ApplyKnowledgeModelClarificationAnswersRequest? restored =
            JsonSerializer.Deserialize<ApplyKnowledgeModelClarificationAnswersRequest>(
                roundTrip,
                ContractJson.Default);

        restored.Should().NotBeNull();
        restored!.Answers.Should().Equal(result!.Answers);
    }
}

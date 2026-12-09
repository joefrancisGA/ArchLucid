using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Governance;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Governance;

[Trait("Category", "Unit")]
public sealed class ElicitationQuestionDeserializationTests
{
    [Fact]
    public void Deserialize_null_rule_keys_yields_empty_list_not_null()
    {
        const string json = """
            {
              "questionKey": "q1",
              "prompt": "prompt",
              "tier": 0,
              "answerKind": 0,
              "ruleKeys": null
            }
            """;

        ElicitationQuestion question = JsonSerializer.Deserialize<ElicitationQuestion>(json, ContractJson.Default)!;

        question.RuleKeys.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_reads_rule_keys_without_a_naming_policy()
    {
        const string json = """{"ruleKeys":["network-encryption-at-rest"]}""";

        ElicitationQuestion question = JsonSerializer.Deserialize<ElicitationQuestion>(json)!;

        question.RuleKeys.Should().Equal("network-encryption-at-rest");
    }

    [Fact]
    public void Serialize_writes_rule_keys_without_a_naming_policy()
    {
        ElicitationQuestion question = new() { RuleKeys = ["network-encryption-at-rest"] };

        using JsonDocument document = JsonDocument.Parse(JsonSerializer.Serialize(question));

        document.RootElement.TryGetProperty("RuleKeys", out _).Should().BeFalse();
        document.RootElement.GetProperty("ruleKeys")[0].GetString().Should().Be("network-encryption-at-rest");
    }

    [Fact]
    public void Deserialize_omitted_rule_keys_yields_empty_list_not_null()
    {
        const string json = """
            {
              "questionKey": "encryption-at-rest",
              "prompt": "Is data encrypted at rest?",
              "tier": 1,
              "answerKind": 0
            }
            """;

        ElicitationQuestion question =
            JsonSerializer.Deserialize<ElicitationQuestion>(json, ContractJson.Default)!;

        question.RuleKeys.Should().NotBeNull().And.BeEmpty();
        question.QuestionKey.Should().Be("encryption-at-rest");
    }
}

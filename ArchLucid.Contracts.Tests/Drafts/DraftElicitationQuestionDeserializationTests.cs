using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Drafts;
using ArchLucid.Contracts.Governance;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Drafts;

[Trait("Category", "Unit")]
public sealed class DraftElicitationQuestionDeserializationTests
{
    private const string PopulatedJson = """
        {
          "questionKey": "region",
          "prompt": "Which region hosts the workload?",
          "tier": "Should",
          "answerKind": "Enum",
          "source": "L1PackExplicit",
          "ruleKeys": [
            "well-architected.region",
            "pack.region"
          ]
        }
        """;

    [Fact]
    public void Deserialize_null_rule_keys_yields_empty_list_not_null()
    {
        const string json = """
            {
              "ruleKeys": null
            }
            """;

        DraftElicitationQuestion? result =
            JsonSerializer.Deserialize<DraftElicitationQuestion>(json, ContractJson.Default);

        result.Should().NotBeNull();
        result!.RuleKeys.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_omitted_payload_uses_zero_enums_and_empty_text()
    {
        const string json = "{}";

        DraftElicitationQuestion? result =
            JsonSerializer.Deserialize<DraftElicitationQuestion>(json, ContractJson.Default);

        result.Should().NotBeNull();
        result!.QuestionKey.Should().BeEmpty();
        result.Prompt.Should().BeEmpty();
        // Omitted enums stay at ordinal zero: Must, Text, and L0Universal.
        result.Tier.Should().Be(ElicitationQuestionTier.Must);
        result.AnswerKind.Should().Be(ElicitationAnswerKind.Text);
        result.Source.Should().Be(ElicitationQuestionSource.L0Universal);
        result.RuleKeys.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_preserves_prompt_enums_and_rule_key_order()
    {
        DraftElicitationQuestion? result =
            JsonSerializer.Deserialize<DraftElicitationQuestion>(PopulatedJson, ContractJson.Default);

        result.Should().NotBeNull();
        result!.QuestionKey.Should().Be("region");
        result.Prompt.Should().Be("Which region hosts the workload?");
        result.Tier.Should().Be(ElicitationQuestionTier.Should);
        result.AnswerKind.Should().Be(ElicitationAnswerKind.Enum);
        result.Source.Should().Be(ElicitationQuestionSource.L1PackExplicit);
        result.RuleKeys.Should().Equal("well-architected.region", "pack.region");
    }

    [Fact]
    public void Deserialize_round_trips_prompt_enums_and_rule_keys()
    {
        DraftElicitationQuestion? result =
            JsonSerializer.Deserialize<DraftElicitationQuestion>(PopulatedJson, ContractJson.Default);

        result.Should().NotBeNull();
        string roundTrip = JsonSerializer.Serialize(result, ContractJson.Default);
        DraftElicitationQuestion? restored =
            JsonSerializer.Deserialize<DraftElicitationQuestion>(roundTrip, ContractJson.Default);

        restored.Should().NotBeNull();
        restored!.QuestionKey.Should().Be(result!.QuestionKey);
        restored.Prompt.Should().Be(result.Prompt);
        restored.Tier.Should().Be(result.Tier);
        restored.AnswerKind.Should().Be(result.AnswerKind);
        restored.Source.Should().Be(result.Source);
        restored.RuleKeys.Should().Equal(result.RuleKeys);
    }
}

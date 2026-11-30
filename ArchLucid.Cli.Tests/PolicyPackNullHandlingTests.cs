using System.Text.Json;

using ArchLucid.Cli.Validation;
using ArchLucid.Contracts.Governance;

using FluentValidation.Results;

namespace ArchLucid.Cli.Tests;

[Collection("Policy pack null slot fixtures")]
[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class PolicyPackNullHandlingTests
{
    [Fact]
    public void Null_question_is_reported_alongside_invalid_rule_references_in_other_questions()
    {
        const string json = """
            {
              "complianceRuleKeys": ["known-rule"],
              "elicitationQuestions": [
                null,
                {
                  "questionKey": "confirm",
                  "prompt": "Has the design been reviewed?",
                  "ruleKeys": ["unlisted-rule"]
                }
              ]
            }
            """;
        PolicyPackContentDocument? doc = JsonSerializer.Deserialize<PolicyPackContentDocument>(
            json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        Assert.NotNull(doc);
        Assert.Equal("unlisted-rule", Assert.Single(doc.ElicitationQuestions[1].RuleKeys));

        ValidationResult result = new PolicyPackContentDocumentValidator().Validate(doc);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.PropertyName == "ElicitationQuestions[0]");
        Assert.Contains(result.Errors, error => error.ErrorMessage.Contains("complianceRuleKeys", StringComparison.Ordinal));
    }

    [Fact]
    public void Known_rule_loading_retains_valid_ids_after_a_null_rule_slot()
    {
        string packDirectory = Path.Combine(AppContext.BaseDirectory, "Compliance", "RulePacks");
        Directory.CreateDirectory(packDirectory);
        string path = Path.Combine(packDirectory, $"null-sample-{Guid.NewGuid():N}.rules.json");
        try
        {
            File.WriteAllText(path, """
                {
                  "rules": [
                    null,
                    { "ruleId": "  null-fixture-valid-rule  " },
                    { "ruleId": null }
                  ]
                }
                """);

            HashSet<string> keys = PolicyPackKnownRuleKeyResolver.TryLoadKnownRuleKeys();

            Assert.Contains("NULL-FIXTURE-VALID-RULE", keys);
            Assert.DoesNotContain(string.Empty, keys);
        }
        finally
        {
            File.Delete(path);
        }
    }
}

[CollectionDefinition("Policy pack null slot fixtures", DisableParallelization = true)]
public sealed class PolicyPackNullSlotFixtureCollection;

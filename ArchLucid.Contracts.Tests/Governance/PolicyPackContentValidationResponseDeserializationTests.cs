using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Governance;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Governance;

[Trait("Category", "Unit")]
public sealed class PolicyPackContentValidationResponseDeserializationTests
{
    [Fact]
    public void Deserialize_null_issues_yields_empty_list_not_null()
    {
        const string json = """
            {
              "valid": true,
              "summary": {},
              "issues": null
            }
            """;

        PolicyPackContentValidationResponse response =
            JsonSerializer.Deserialize<PolicyPackContentValidationResponse>(json, ContractJson.Default)!;

        response.Issues.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_null_summary_yields_non_null_summary_not_null()
    {
        const string json = """
            {
              "valid": true,
              "summary": null,
              "issues": []
            }
            """;

        PolicyPackContentValidationResponse response =
            JsonSerializer.Deserialize<PolicyPackContentValidationResponse>(json, ContractJson.Default)!;

        response.Summary.Should().NotBeNull();
    }

    [Fact]
    public void Deserialize_omitted_issues_yields_empty_list_not_null()
    {
        const string json = """
            {
              "valid": false,
              "summary": {
                "errorCount": 1,
                "warningCount": 0
              }
            }
            """;

        PolicyPackContentValidationResponse response =
            JsonSerializer.Deserialize<PolicyPackContentValidationResponse>(json, ContractJson.Default)!;

        response.Issues.Should().NotBeNull().And.BeEmpty();
        response.Valid.Should().BeFalse();
    }

    [Fact]
    public void Deserialize_populated_issue_preserves_kind_message_and_path()
    {
        const string json = """
            {
              "valid": false,
              "summary": {
                "errorCount": 1,
                "warningCount": 0
              },
              "issues": [
                {
                  "kind": 1,
                  "message": "Unknown compliance rule key",
                  "path": "complianceRuleKeys[0]"
                }
              ]
            }
            """;

        PolicyPackContentValidationResponse response =
            JsonSerializer.Deserialize<PolicyPackContentValidationResponse>(json, ContractJson.Default)!;

        var issue = response.Issues.Should().ContainSingle().Which;
        issue.Message.Should().Contain("compliance rule");
        issue.Path.Should().Be("complianceRuleKeys[0]");
    }
}

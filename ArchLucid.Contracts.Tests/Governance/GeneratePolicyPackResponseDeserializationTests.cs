using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Governance;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Governance;

[Trait("Category", "Unit")]
public sealed class GeneratePolicyPackResponseDeserializationTests
{
    [Fact]
    public void Deserialize_null_validation_warnings_yields_empty_list_not_null()
    {
        const string json = """
            {
              "curatedRulesDocumentJson": "{}",
              "validationWarnings": null
            }
            """;

        GeneratePolicyPackResponse response =
            JsonSerializer.Deserialize<GeneratePolicyPackResponse>(json, ContractJson.CamelCaseCompact)!;

        response.ValidationWarnings.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_null_validation_warnings_with_default_serializer_yields_empty_list()
    {
        const string json = """
            {
              "curatedRulesDocumentJson": "{}",
              "validationWarnings": null,
              "requiresHumanReview": true
            }
            """;

        GeneratePolicyPackResponse response =
            JsonSerializer.Deserialize<GeneratePolicyPackResponse>(json, ContractJson.Default)!;

        response.ValidationWarnings.Should().NotBeNull().And.BeEmpty();
        response.RequiresHumanReview.Should().BeTrue();
    }

    [Fact]
    public void Deserialize_populated_validation_warnings_round_trip_strings()
    {
        const string json = """
            {
              "curatedRulesDocumentJson": "{\"schemaVersion\":1}",
              "validationWarnings": [ "Rule key not in catalog" ],
              "requiresHumanReview": true
            }
            """;

        GeneratePolicyPackResponse response =
            JsonSerializer.Deserialize<GeneratePolicyPackResponse>(json, ContractJson.Default)!;

        response.ValidationWarnings.Should().ContainSingle().Which.Should().Contain("catalog");
    }
}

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
            JsonSerializer.Deserialize<GeneratePolicyPackResponse>(json, ContractJson.Default)!;

        response.ValidationWarnings.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_omitted_validation_warnings_yields_empty_list_not_null()
    {
        const string json = """
            {
              "curatedRulesDocumentJson": "{\"schemaVersion\":1}",
              "requiresHumanReview": true
            }
            """;

        GeneratePolicyPackResponse response =
            JsonSerializer.Deserialize<GeneratePolicyPackResponse>(json, ContractJson.Default)!;

        response.ValidationWarnings.Should().NotBeNull().And.BeEmpty();
        response.CuratedRulesDocumentJson.Should().Contain("schemaVersion");
        response.RequiresHumanReview.Should().BeTrue();
    }

    [Fact]
    public void Deserialize_round_trips_disclaimer_warnings_and_curated_document_json()
    {
        const string json = """
            {
              "disclaimer": "Custom disclaimer for human review.",
              "curatedRulesDocumentJson": "{\"schemaVersion\":1,\"rules\":[]}",
              "validationWarnings": ["severity mapping incomplete"],
              "requiresHumanReview": true
            }
            """;

        GeneratePolicyPackResponse response =
            JsonSerializer.Deserialize<GeneratePolicyPackResponse>(json, ContractJson.Default)!;

        response.Disclaimer.Should().Be("Custom disclaimer for human review.");
        response.ValidationWarnings.Should().ContainSingle("severity mapping incomplete");
        response.CuratedRulesDocumentJson.Should().Contain("\"rules\"");

        string roundTrip = JsonSerializer.Serialize(response, ContractJson.Default);
        GeneratePolicyPackResponse restored =
            JsonSerializer.Deserialize<GeneratePolicyPackResponse>(roundTrip, ContractJson.Default)!;

        restored.Disclaimer.Should().Be(response.Disclaimer);
        restored.ValidationWarnings.Should().Equal(response.ValidationWarnings);
        restored.CuratedRulesDocumentJson.Should().Be(response.CuratedRulesDocumentJson);
        restored.RequiresHumanReview.Should().BeTrue();
    }

    [Fact]
    public void Deserialize_omitted_disclaimer_uses_default_human_review_disclaimer()
    {
        const string json = """
            {
              "curatedRulesDocumentJson": "{}",
              "validationWarnings": []
            }
            """;

        GeneratePolicyPackResponse response =
            JsonSerializer.Deserialize<GeneratePolicyPackResponse>(json, ContractJson.Default)!;

        response.Disclaimer.Should().Be(DraftPolicyPackRuleResponse.DefaultDisclaimer);
        response.RequiresHumanReview.Should().BeTrue();
    }
}
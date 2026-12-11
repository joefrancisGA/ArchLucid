using System.Text.Json;

using ArchLucid.Contracts.Admin;
using ArchLucid.Contracts.Common;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Admin;

[Trait("Category", "Unit")]
public sealed class AdminTokenClaimsDiagnosticResponseDeserializationTests
{
    private const string PopulatedClaimsJson = """
        {
          "resolvedRoles": ["Reviewer", "Operator"],
          "unmappedValues": ["custom-claim"],
          "warnings": ["Ignored an empty role value"]
        }
        """;

    [Fact]
    public void Deserialize_null_list_properties_yields_empty_lists_not_null()
    {
        const string json = """
            {
              "resolvedRoles": null,
              "unmappedValues": null,
              "warnings": null
            }
            """;

        AdminTokenClaimsDiagnosticResponse? result =
            JsonSerializer.Deserialize<AdminTokenClaimsDiagnosticResponse>(json, ContractJson.Default);

        result.Should().NotBeNull();
        result!.ResolvedRoles.Should().NotBeNull().And.BeEmpty();
        result.UnmappedValues.Should().NotBeNull().And.BeEmpty();
        result.Warnings.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_omitted_token_claim_lists_keep_empty_defaults()
    {
        const string json = "{}";

        AdminTokenClaimsDiagnosticResponse? result =
            JsonSerializer.Deserialize<AdminTokenClaimsDiagnosticResponse>(json, ContractJson.Default);

        result.Should().NotBeNull();
        // Omitted properties never call init setters, so the field initializers stay in place.
        result!.ResolvedRoles.Should().NotBeNull().And.BeEmpty();
        result.UnmappedValues.Should().NotBeNull().And.BeEmpty();
        result.Warnings.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_round_trips_populated_token_claim_lists()
    {
        AdminTokenClaimsDiagnosticResponse? result =
            JsonSerializer.Deserialize<AdminTokenClaimsDiagnosticResponse>(PopulatedClaimsJson, ContractJson.Default);

        result.Should().NotBeNull();
        string roundTrip = JsonSerializer.Serialize(result, ContractJson.Default);
        AdminTokenClaimsDiagnosticResponse? restored =
            JsonSerializer.Deserialize<AdminTokenClaimsDiagnosticResponse>(roundTrip, ContractJson.Default);

        restored.Should().NotBeNull();
        restored!.ResolvedRoles.Should().Equal("Reviewer", "Operator");
        restored.UnmappedValues.Should().Equal("custom-claim");
        restored.Warnings.Should().Equal("Ignored an empty role value");
    }
}

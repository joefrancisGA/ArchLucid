using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Governance;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Governance;

[Trait("Category", "Unit")]
public sealed class ReplaceGovernanceEnvironmentCatalogRequestDeserializationTests
{
    [Fact]
    public void Deserialize_null_collection_properties_yields_empty_lists_not_null()
    {
        const string json = """
            {
              "environments": null,
              "transitions": null
            }
            """;

        ReplaceGovernanceEnvironmentCatalogRequest request =
            JsonSerializer.Deserialize<ReplaceGovernanceEnvironmentCatalogRequest>(json, ContractJson.Default)!;

        request.Environments.Should().NotBeNull().And.BeEmpty();
        request.Transitions.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_omitted_collections_yields_empty_lists_not_null()
    {
        const string json = "{}";

        ReplaceGovernanceEnvironmentCatalogRequest request =
            JsonSerializer.Deserialize<ReplaceGovernanceEnvironmentCatalogRequest>(json, ContractJson.Default)!;

        request.Environments.Should().NotBeNull().And.BeEmpty();
        request.Transitions.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_round_trips_environments_and_transitions()
    {
        const string json = """
            {
              "environments": [
                {
                  "slug": "dev",
                  "displayName": "Development",
                  "sortOrder": 1,
                  "isActive": true
                },
                {
                  "slug": "prod",
                  "displayName": "Production",
                  "sortOrder": 2,
                  "isActive": true
                }
              ],
              "transitions": [
                {
                  "sourceSlug": "dev",
                  "targetSlug": "prod"
                }
              ]
            }
            """;

        ReplaceGovernanceEnvironmentCatalogRequest request =
            JsonSerializer.Deserialize<ReplaceGovernanceEnvironmentCatalogRequest>(json, ContractJson.Default)!;

        request.Environments.Should().HaveCount(2);
        request.Environments[0].Slug.Should().Be("dev");
        request.Environments[0].DisplayName.Should().Be("Development");
        request.Environments[0].SortOrder.Should().Be(1);
        request.Environments[1].Slug.Should().Be("prod");
        request.Transitions.Should().ContainSingle();
        request.Transitions[0].SourceSlug.Should().Be("dev");
        request.Transitions[0].TargetSlug.Should().Be("prod");

        string roundTrip = JsonSerializer.Serialize(request, ContractJson.Default);

        // Validate the external JSON contract shape (property names/casing),
        // not just that serialization+deserialization are symmetric.
        roundTrip.Should().Contain("\"environments\"");
        roundTrip.Should().Contain("\"transitions\"");
        roundTrip.Should().Contain("\"displayName\"");
        roundTrip.Should().Contain("\"sortOrder\"");
        roundTrip.Should().Contain("\"isActive\"");
        roundTrip.Should().Contain("\"sourceSlug\"");
        roundTrip.Should().Contain("\"targetSlug\"");

        roundTrip.Should().NotContain("\"Environments\"");
        roundTrip.Should().NotContain("\"Transitions\"");
        roundTrip.Should().NotContain("\"DisplayName\"");
        roundTrip.Should().NotContain("\"SortOrder\"");
        roundTrip.Should().NotContain("\"IsActive\"");
        roundTrip.Should().NotContain("\"SourceSlug\"");
        roundTrip.Should().NotContain("\"TargetSlug\"");

        ReplaceGovernanceEnvironmentCatalogRequest restored =
            JsonSerializer.Deserialize<ReplaceGovernanceEnvironmentCatalogRequest>(roundTrip, ContractJson.Default)!;

        restored.Environments.Should().HaveCount(2);
        restored.Environments[1].DisplayName.Should().Be("Production");
        restored.Transitions.Should().ContainSingle();
        restored.Transitions[0].TargetSlug.Should().Be("prod");
    }
}
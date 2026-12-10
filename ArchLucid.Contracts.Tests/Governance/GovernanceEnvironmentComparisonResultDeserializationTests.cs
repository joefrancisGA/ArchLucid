using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Governance.Preview;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Governance;

[Trait("Category", "Unit")]
public sealed class GovernanceEnvironmentComparisonResultDeserializationTests
{
    [Fact]
    public void Deserialize_null_list_properties_yields_empty_lists_not_null()
    {
        const string json = """
            {
              "differences": null,
              "notes": null
            }
            """;

        GovernanceEnvironmentComparisonResult? result =
            JsonSerializer.Deserialize<GovernanceEnvironmentComparisonResult>(json, ContractJson.CamelCaseCompact);

        result.Should().NotBeNull();
        result!.Differences.Should().NotBeNull().And.BeEmpty();
        result.Notes.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_null_list_properties_with_default_serializer_yields_empty_lists()
    {
        const string json = """
            {
              "sourceEnvironment": "staging",
              "targetEnvironment": "production",
              "differences": null,
              "notes": null
            }
            """;

        GovernanceEnvironmentComparisonResult? result =
            JsonSerializer.Deserialize<GovernanceEnvironmentComparisonResult>(json, ContractJson.Default);

        result.Should().NotBeNull();
        result!.Differences.Should().NotBeNull().And.BeEmpty();
        result.Notes.Should().NotBeNull().And.BeEmpty();
        result.SourceEnvironment.Should().Be("staging");
    }

    [Fact]
    public void Deserialize_populated_differences_and_notes_round_trip_fields()
    {
        const string json = """
            {
              "sourceEnvironment": "dev",
              "targetEnvironment": "test",
              "differences": [
                {
                  "key": "api-gateway",
                  "changeType": "Changed",
                  "currentValue": "v1",
                  "previewValue": "v2"
                }
              ],
              "notes": [
                "Target slot has no active manifest"
              ]
            }
            """;

        GovernanceEnvironmentComparisonResult? result =
            JsonSerializer.Deserialize<GovernanceEnvironmentComparisonResult>(json, ContractJson.Default);

        result.Should().NotBeNull();
        var diff = result!.Differences.Should().ContainSingle().Which;
        diff.Key.Should().Be("api-gateway");
        diff.ChangeType.Should().Be("Changed");
        result.Notes.Should().ContainSingle().Which.Should().Contain("no active manifest");
    }
}

using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Governance.Preview;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Governance;

[Trait("Category", "Unit")]
public sealed class GovernancePreviewResultDeserializationTests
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

        GovernancePreviewResult? result =
            JsonSerializer.Deserialize<GovernancePreviewResult>(json, ContractJson.CamelCaseCompact);

        result.Should().NotBeNull();
        result!.Differences.Should().NotBeNull().And.BeEmpty();
        result.Notes.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_omitted_list_properties_yields_empty_lists_not_null()
    {
        const string json = """
            {
              "environment": "prod",
              "previewRunId": "run-candidate",
              "previewManifestVersion": "2.0.0"
            }
            """;

        GovernancePreviewResult? result =
            JsonSerializer.Deserialize<GovernancePreviewResult>(json, ContractJson.CamelCaseCompact);

        result.Should().NotBeNull();
        result!.Differences.Should().NotBeNull().And.BeEmpty();
        result.Notes.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_round_trips_environment_fields_diff_items_and_notes()
    {
        const string json = """
            {
              "environment": "test",
              "currentRunId": "run-current",
              "currentManifestVersion": "1.1.0",
              "previewRunId": "run-next",
              "previewManifestVersion": "1.2.0",
              "differences": [
                {
                  "key": "api-gateway",
                  "changeType": "Changed",
                  "currentValue": "v1",
                  "previewValue": "v2"
                }
              ],
              "notes": [
                "Advisory: diff-only promotion preview."
              ]
            }
            """;

        GovernancePreviewResult? result =
            JsonSerializer.Deserialize<GovernancePreviewResult>(json, ContractJson.CamelCaseCompact);

        result.Should().NotBeNull();
        result!.Environment.Should().Be("test");
        result.CurrentRunId.Should().Be("run-current");
        result.PreviewManifestVersion.Should().Be("1.2.0");
        result.Differences.Should().ContainSingle();
        result.Differences[0].Key.Should().Be("api-gateway");
        result.Differences[0].ChangeType.Should().Be("Changed");
        result.Notes.Should().ContainSingle()
            .Which.Should().Contain("diff-only");
    }
}

using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Governance;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Governance;

[Trait("Category", "Unit")]
public sealed class PolicyPackDryRunRunItemDeserializationTests
{
    [Fact]
    public void Deserialize_null_list_properties_yields_empty_lists_not_null()
    {
        const string json = """
            {
              "findingsBySeverity": null,
              "thresholdOutcomes": null
            }
            """;

        PolicyPackDryRunRunItem? result =
            JsonSerializer.Deserialize<PolicyPackDryRunRunItem>(json, ContractJson.CamelCaseCompact);

        result.Should().NotBeNull();
        result!.FindingsBySeverity.Should().NotBeNull().And.BeEmpty();
        result.ThresholdOutcomes.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_omitted_list_properties_yields_empty_lists_not_null()
    {
        const string json = """
            {
              "runId": "run-1",
              "runMissing": false,
              "wouldBlock": false
            }
            """;

        PolicyPackDryRunRunItem? result =
            JsonSerializer.Deserialize<PolicyPackDryRunRunItem>(json, ContractJson.CamelCaseCompact);

        result.Should().NotBeNull();
        result!.FindingsBySeverity.Should().NotBeNull().And.BeEmpty();
        result.ThresholdOutcomes.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_run_missing_row_preserves_flags_and_run_id()
    {
        const string json = """
            {
              "runId": "missing-run",
              "runMissing": true,
              "wouldBlock": false,
              "findingsBySeverity": [],
              "thresholdOutcomes": []
            }
            """;

        PolicyPackDryRunRunItem? result =
            JsonSerializer.Deserialize<PolicyPackDryRunRunItem>(json, ContractJson.CamelCaseCompact);

        result.Should().NotBeNull();
        result!.RunId.Should().Be("missing-run");
        result.RunMissing.Should().BeTrue();
        result.WouldBlock.Should().BeFalse();
        result.FindingsBySeverity.Should().BeEmpty();
        result.ThresholdOutcomes.Should().BeEmpty();
    }

    [Fact]
    public void Deserialize_would_block_round_trips_with_threshold_outcomes()
    {
        const string json = """
            {
              "runId": "run-2",
              "runMissing": false,
              "wouldBlock": true,
              "findingsBySeverity": [
                { "severity": "Critical", "count": 3 }
              ],
              "thresholdOutcomes": [
                {
                  "key": "maxCriticalFindings",
                  "proposedValue": 2,
                  "actualValue": 3,
                  "wouldBreach": true
                }
              ]
            }
            """;

        PolicyPackDryRunRunItem? result =
            JsonSerializer.Deserialize<PolicyPackDryRunRunItem>(json, ContractJson.CamelCaseCompact);

        result.Should().NotBeNull();
        result!.WouldBlock.Should().BeTrue();
        result.ThresholdOutcomes.Should().ContainSingle();
        result.ThresholdOutcomes[0].Key.Should().Be("maxCriticalFindings");
        result.ThresholdOutcomes[0].WouldBreach.Should().BeTrue();
        result.FindingsBySeverity.Should().ContainSingle();
        result.FindingsBySeverity[0].Severity.Should().Be("Critical");
        result.FindingsBySeverity[0].Count.Should().Be(3);
    }
}

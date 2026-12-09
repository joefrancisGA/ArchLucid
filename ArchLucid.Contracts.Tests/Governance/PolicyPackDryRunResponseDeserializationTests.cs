using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Governance;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Governance;

[Trait("Category", "Unit")]
public sealed class PolicyPackDryRunResponseDeserializationTests
{
    [Fact]
    public void Deserialize_null_items_yields_empty_list_not_null()
    {
        const string json = """
            {
              "items": null
            }
            """;

        PolicyPackDryRunResponse? response =
            JsonSerializer.Deserialize<PolicyPackDryRunResponse>(json, ContractJson.CamelCaseCompact);

        response.Should().NotBeNull();
        response!.Items.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_null_delta_counts_yields_non_null_counts_not_null()
    {
        const string json = """
            {
              "deltaCounts": null
            }
            """;

        PolicyPackDryRunResponse? response =
            JsonSerializer.Deserialize<PolicyPackDryRunResponse>(json, ContractJson.CamelCaseCompact);

        response.Should().NotBeNull();
        response!.DeltaCounts.Should().NotBeNull();
    }

    [Fact]
    public void Deserialize_omitted_items_yields_empty_list_not_null()
    {
        const string json = """
            {
              "policyPackId": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
              "evaluatedUtc": "2026-03-01T10:00:00Z",
              "page": 1,
              "pageSize": 20,
              "totalRequestedRuns": 0,
              "returnedRuns": 0
            }
            """;

        PolicyPackDryRunResponse? response =
            JsonSerializer.Deserialize<PolicyPackDryRunResponse>(json, ContractJson.CamelCaseCompact);

        response.Should().NotBeNull();
        response!.Items.Should().NotBeNull().And.BeEmpty();
        response.DeltaCounts.Should().NotBeNull();
    }

    [Fact]
    public void Deserialize_round_trips_pagination_delta_counts_and_run_items()
    {
        const string json = """
            {
              "policyPackId": "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb",
              "evaluatedUtc": "2026-03-02T12:00:00Z",
              "page": 2,
              "pageSize": 10,
              "totalRequestedRuns": 25,
              "returnedRuns": 1,
              "proposedThresholdsRedactedJson": "{\"maxCriticalFindings\":\"2\"}",
              "deltaCounts": {
                "evaluated": 25,
                "wouldBlock": 3,
                "wouldAllow": 21,
                "runMissing": 1
              },
              "items": [
                {
                  "runId": "run-99",
                  "runMissing": false,
                  "wouldBlock": true,
                  "findingsBySeverity": [],
                  "thresholdOutcomes": []
                }
              ]
            }
            """;

        PolicyPackDryRunResponse? response =
            JsonSerializer.Deserialize<PolicyPackDryRunResponse>(json, ContractJson.CamelCaseCompact);

        response.Should().NotBeNull();
        response!.PolicyPackId.Should().Be(Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"));
        response.Page.Should().Be(2);
        response.TotalRequestedRuns.Should().Be(25);
        response.ProposedThresholdsRedactedJson.Should().Contain("maxCriticalFindings");
        response.DeltaCounts.WouldBlock.Should().Be(3);
        response.DeltaCounts.RunMissing.Should().Be(1);
        response.Items.Should().ContainSingle();
        response.Items[0].RunId.Should().Be("run-99");
        response.Items[0].WouldBlock.Should().BeTrue();
    }
}

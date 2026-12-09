using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Governance.PolicyPacks;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Governance.PolicyPacks;

[Trait("Category", "Unit")]
public sealed class PolicyPackSimulateBulkSummaryDeserializationTests
{
    [Fact]
    public void Deserialize_null_results_yields_empty_list_not_null()
    {
        const string json = """
            {
              "policyPackId": "00000000-0000-0000-0000-000000000001",
              "policyPackVersion": "1.0.0",
              "requestedRunCount": 0,
              "evaluatedRunCount": 0,
              "notFoundRunCount": 0,
              "wouldBlockCommitCount": 0,
              "results": null
            }
            """;

        PolicyPackSimulateBulkSummary summary =
            JsonSerializer.Deserialize<PolicyPackSimulateBulkSummary>(json, ContractJson.Default)!;

        summary.Results.Should().NotBeNull().And.BeEmpty();
        summary.PolicyPackId.Should().Be(Guid.Parse("00000000-0000-0000-0000-000000000001"));
        summary.PolicyPackVersion.Should().Be("1.0.0");
    }

    [Fact]
    public void Deserialize_omitted_results_preserves_aggregate_counts()
    {
        const string json = """
            {
              "policyPackId": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
              "policyPackVersion": "2.0.0",
              "requestedRunCount": 4,
              "evaluatedRunCount": 3,
              "notFoundRunCount": 1,
              "wouldBlockCommitCount": 2
            }
            """;

        PolicyPackSimulateBulkSummary summary =
            JsonSerializer.Deserialize<PolicyPackSimulateBulkSummary>(json, ContractJson.Default)!;

        summary.RequestedRunCount.Should().Be(4);
        summary.EvaluatedRunCount.Should().Be(3);
        summary.NotFoundRunCount.Should().Be(1);
        summary.WouldBlockCommitCount.Should().Be(2);
        summary.Results.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_round_trips_per_run_outcomes()
    {
        const string json = """
            {
              "policyPackId": "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb",
              "policyPackVersion": "3.1.0",
              "requestedRunCount": 2,
              "evaluatedRunCount": 1,
              "notFoundRunCount": 1,
              "wouldBlockCommitCount": 1,
              "results": [
                {
                  "runId": "run-found",
                  "found": true,
                  "wouldBlockCommit": true
                },
                {
                  "runId": "run-missing",
                  "found": false,
                  "wouldBlockCommit": null
                }
              ]
            }
            """;

        PolicyPackSimulateBulkSummary summary =
            JsonSerializer.Deserialize<PolicyPackSimulateBulkSummary>(json, ContractJson.Default)!;

        summary.Results.Should().HaveCount(2);
        summary.Results[0].RunId.Should().Be("run-found");
        summary.Results[0].Found.Should().BeTrue();
        summary.Results[0].WouldBlockCommit.Should().BeTrue();
        summary.Results[1].Found.Should().BeFalse();
        summary.Results[1].WouldBlockCommit.Should().BeNull();

        string roundTrip = JsonSerializer.Serialize(summary, ContractJson.Default);
        PolicyPackSimulateBulkSummary restored =
            JsonSerializer.Deserialize<PolicyPackSimulateBulkSummary>(roundTrip, ContractJson.Default)!;

        restored.PolicyPackId.Should().Be(summary.PolicyPackId);
        restored.WouldBlockCommitCount.Should().Be(1);
        restored.Results.Should().HaveCount(2);

        restored.Results[0].RunId.Should().Be("run-found");
        restored.Results[0].Found.Should().BeTrue();
        restored.Results[0].WouldBlockCommit.Should().BeTrue();

        restored.Results[1].RunId.Should().Be("run-missing");
        restored.Results[1].Found.Should().BeFalse();
        restored.Results[1].WouldBlockCommit.Should().BeNull();
    }
}
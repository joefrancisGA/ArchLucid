using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Governance;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Governance;

[Trait("Category", "Unit")]
public sealed class GovernanceDashboardSummaryDeserializationTests
{
    [Fact]
    public void Deserialize_null_collection_properties_yields_empty_lists_not_null()
    {
        const string json = """
            {
              "pendingApprovals": null,
              "recentDecisions": null,
              "recentChanges": null,
              "pendingCount": 0,
              "totalPromptTokens": 0,
              "totalCompletionTokens": 0
            }
            """;

        GovernanceDashboardSummary summary =
            JsonSerializer.Deserialize<GovernanceDashboardSummary>(json, ContractJson.Default)!;

        summary.PendingApprovals.Should().NotBeNull().And.BeEmpty();
        summary.RecentDecisions.Should().NotBeNull().And.BeEmpty();
        summary.RecentChanges.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_omitted_collection_properties_yields_empty_lists_not_null()
    {
        const string json = """
            {
              "pendingCount": 0,
              "totalPromptTokens": 0,
              "totalCompletionTokens": 0
            }
            """;

        GovernanceDashboardSummary summary =
            JsonSerializer.Deserialize<GovernanceDashboardSummary>(json, ContractJson.Default)!;

        summary.PendingApprovals.Should().NotBeNull().And.BeEmpty();
        summary.RecentDecisions.Should().NotBeNull().And.BeEmpty();
        summary.RecentChanges.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_round_trips_token_totals_and_recent_change_entry()
    {
        const string json = """
            {
              "pendingCount": 1,
              "totalPromptTokens": 1200,
              "totalCompletionTokens": 340,
              "pendingApprovals": [
                {
                  "tenantId": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
                  "workspaceId": "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb",
                  "projectId": "cccccccc-cccc-cccc-cccc-cccccccccccc",
                  "runId": "run-pending",
                  "status": "Submitted"
                }
              ],
              "recentChanges": [
                {
                  "changeLogId": "dddddddd-dddd-dddd-dddd-dddddddddddd",
                  "policyPackId": "eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee",
                  "tenantId": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
                  "workspaceId": "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb",
                  "projectId": "cccccccc-cccc-cccc-cccc-cccccccccccc",
                  "changeType": "thresholdUpdated",
                  "changedBy": "owner@example.com",
                  "changedUtc": "2026-05-01T08:00:00Z"
                }
              ]
            }
            """;

        GovernanceDashboardSummary summary =
            JsonSerializer.Deserialize<GovernanceDashboardSummary>(json, ContractJson.Default)!;

        summary.PendingCount.Should().Be(1);
        summary.TotalPromptTokens.Should().Be(1200);
        summary.TotalCompletionTokens.Should().Be(340);
        summary.PendingApprovals.Should().ContainSingle();
        summary.PendingApprovals[0].RunId.Should().Be("run-pending");
        summary.RecentChanges.Should().ContainSingle();
        summary.RecentChanges[0].ChangeType.Should().Be("thresholdUpdated");
        summary.RecentDecisions.Should().BeEmpty();
    }
}

using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Governance;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Governance;

[Trait("Category", "Unit")]
public sealed class GovernanceReviewsAwaitingActionResponseDeserializationTests
{
    [Fact]
    public void Deserialize_null_items_yields_empty_list_not_null()
    {
        const string json = """
            {
              "items": null
            }
            """;

        GovernanceReviewsAwaitingActionResponse response =
            JsonSerializer.Deserialize<GovernanceReviewsAwaitingActionResponse>(json, ContractJson.Default)!;

        response.Items.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_omitted_items_yields_empty_list_not_null()
    {
        const string json = """
            {
            }
            """;

        GovernanceReviewsAwaitingActionResponse response =
            JsonSerializer.Deserialize<GovernanceReviewsAwaitingActionResponse>(json, ContractJson.Default)!;

        response.Items.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_populated_item_preserves_recurrence_commit_fields()
    {
        const string json = """
            {
              "items": [
                {
                  "runId": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
                  "name": "Weekly security review",
                  "executedUtc": "2026-02-01T08:00:00Z",
                  "sourceRunId": "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb",
                  "newFindingCount": 4
                }
              ]
            }
            """;

        GovernanceReviewsAwaitingActionResponse response =
            JsonSerializer.Deserialize<GovernanceReviewsAwaitingActionResponse>(json, ContractJson.Default)!;

        var item = response.Items.Should().ContainSingle().Which;
        item.Name.Should().Be("Weekly security review");
        item.NewFindingCount.Should().Be(4);
        item.SourceRunId.Should().Be(Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"));
    }
}

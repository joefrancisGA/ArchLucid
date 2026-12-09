using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Governance;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Governance;

[Trait("Category", "Unit")]
public sealed class PreFinalizeChecklistResultDeserializationTests
{
    [Fact]
    public void Deserialize_null_items_yields_empty_list_not_null()
    {
        const string json = """
            {
              "runId": "run-1",
              "readyToFinalize": true,
              "items": null,
              "advisoryCount": 0,
              "blockingCount": 0,
              "preCommitGateEnabled": false
            }
            """;

        PreFinalizeChecklistResult result =
            JsonSerializer.Deserialize<PreFinalizeChecklistResult>(json, ContractJson.Default)!;

        result.Items.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_omitted_items_yields_empty_list_not_null()
    {
        const string json = """
            {
              "runId": "run-9",
              "readyToFinalize": false,
              "advisoryCount": 1,
              "blockingCount": 1,
              "preCommitGateEnabled": true
            }
            """;

        PreFinalizeChecklistResult result =
            JsonSerializer.Deserialize<PreFinalizeChecklistResult>(json, ContractJson.Default)!;

        result.Items.Should().NotBeNull().And.BeEmpty();
        result.PreCommitGateEnabled.Should().BeTrue();
    }

    [Fact]
    public void Deserialize_populated_checklist_item_preserves_blocking_status()
    {
        const string json = """
            {
              "runId": "run-10",
              "readyToFinalize": false,
              "items": [
                {
                  "itemId": "policy-pack",
                  "title": "Policy pack assignment",
                  "detail": "Assign a pack before finalize",
                  "status": 2
                }
              ],
              "advisoryCount": 0,
              "blockingCount": 1,
              "preCommitGateEnabled": true
            }
            """;

        PreFinalizeChecklistResult result =
            JsonSerializer.Deserialize<PreFinalizeChecklistResult>(json, ContractJson.Default)!;

        var item = result.Items.Should().ContainSingle().Which;
        item.Status.Should().Be(PreFinalizeChecklistItemStatus.Blocking);
        item.Title.Should().Be("Policy pack assignment");
    }
}

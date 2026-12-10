using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.InfraEvidence;

[Trait("Category", "Unit")]
public sealed class CloudResourceRemediationStreamPageDeserializationTests
{
    private const string PopulatedJson = """
        {
          "page": 2,
          "pageSize": 1,
          "totalCount": 3,
          "hasMore": true,
          "items": [
            {
              "instanceId": "11111111-1111-1111-1111-111111111111",
              "patternKey": "storage.public",
              "status": "Open"
            },
            {
              "instanceId": "22222222-2222-2222-2222-222222222222",
              "patternKey": "lock.missing",
              "status": "InProgress"
            }
          ]
        }
        """;

    [Fact]
    public void Deserialize_null_items_yields_empty_list_not_null()
    {
        const string json = """
            {
              "items": null
            }
            """;

        CloudResourceRemediationStreamPage? page =
            JsonSerializer.Deserialize<CloudResourceRemediationStreamPage>(json, ContractJson.Default);

        page.Should().NotBeNull();
        page!.Items.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_omitted_payload_keeps_zero_page_and_empty_items()
    {
        const string json = "{}";

        CloudResourceRemediationStreamPage? page =
            JsonSerializer.Deserialize<CloudResourceRemediationStreamPage>(json, ContractJson.Default);

        page.Should().NotBeNull();
        // Omitted numbers stay zero and omitted bool stays false.
        page!.Page.Should().Be(0);
        page.PageSize.Should().Be(0);
        page.TotalCount.Should().Be(0);
        page.HasMore.Should().BeFalse();
        page.Items.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_preserves_page_fields_and_item_order()
    {
        CloudResourceRemediationStreamPage? page =
            JsonSerializer.Deserialize<CloudResourceRemediationStreamPage>(PopulatedJson, ContractJson.Default);

        page.Should().NotBeNull();
        AssertPopulatedPage(page!);
    }

    [Fact]
    public void Deserialize_round_trips_page_fields_and_items()
    {
        CloudResourceRemediationStreamPage? page =
            JsonSerializer.Deserialize<CloudResourceRemediationStreamPage>(PopulatedJson, ContractJson.Default);

        page.Should().NotBeNull();
        string roundTrip = JsonSerializer.Serialize(page, ContractJson.Default);
        CloudResourceRemediationStreamPage? restored =
            JsonSerializer.Deserialize<CloudResourceRemediationStreamPage>(roundTrip, ContractJson.Default);

        restored.Should().NotBeNull();
        AssertPopulatedPage(restored!);
        restored.Items.Should().Equal(page!.Items, ItemEquals);
    }

    private static void AssertPopulatedPage(CloudResourceRemediationStreamPage page)
    {
        page.Page.Should().Be(2);
        page.PageSize.Should().Be(1);
        page.TotalCount.Should().Be(3);
        page.HasMore.Should().BeTrue();
        page.Items.Should().HaveCount(2);
        AssertItem(page.Items[0], "11111111-1111-1111-1111-111111111111", "storage.public", "Open");
        AssertItem(page.Items[1], "22222222-2222-2222-2222-222222222222", "lock.missing", "InProgress");
    }

    private static void AssertItem(
        CloudResourceRemediationHubItem item,
        string instanceId,
        string patternKey,
        string status)
    {
        item.InstanceId.Should().Be(Guid.Parse(instanceId));
        item.PatternKey.Should().Be(patternKey);
        item.Status.Should().Be(status);
    }

    private static bool ItemEquals(CloudResourceRemediationHubItem left, CloudResourceRemediationHubItem right)
    {
        return left.InstanceId == right.InstanceId
            && left.PatternKey == right.PatternKey
            && left.Status == right.Status;
    }
}

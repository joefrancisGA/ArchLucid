using System.Globalization;
using System.Text.Json;

using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Common;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Architecture;

[Trait("Category", "Unit")]
public sealed class ArchitectureIdentityListPageDeserializationTests
{
    private static readonly Guid ArchitectureId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");

    private static readonly Guid CurrentDraftId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");

    private const string PopulatedJson = """
        {
          "items": [
            {
              "architectureId": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
              "displayName": "Payments",
              "updatedUtc": "2026-12-09T22:15:00Z",
              "currentDraftId": "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb",
              "draftCount": 2,
              "reviewCount": 1
            }
          ],
          "totalCount": 2,
          "page": 1,
          "pageSize": 1,
          "archivedHiddenCount": 3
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

        ArchitectureIdentityListPage? result =
            JsonSerializer.Deserialize<ArchitectureIdentityListPage>(json, ContractJson.Default);

        result.Should().NotBeNull();
        result!.Items.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_omitted_payload_uses_paging_defaults_and_empty_items()
    {
        const string json = "{}";

        ArchitectureIdentityListPage? result =
            JsonSerializer.Deserialize<ArchitectureIdentityListPage>(json, ContractJson.Default);

        result.Should().NotBeNull();
        result!.Items.Should().NotBeNull().And.BeEmpty();
        result.TotalCount.Should().Be(0);
        result.Page.Should().Be(1);
        result.PageSize.Should().Be(50);
        result.ArchivedHiddenCount.Should().Be(0);
        result.HasMore.Should().BeFalse();
    }

    [Fact]
    public void Deserialize_preserves_identity_row_and_derives_has_more()
    {
        ArchitectureIdentityListPage? result =
            JsonSerializer.Deserialize<ArchitectureIdentityListPage>(PopulatedJson, ContractJson.Default);

        result.Should().NotBeNull();
        result!.TotalCount.Should().Be(2);
        result.Page.Should().Be(1);
        result.PageSize.Should().Be(1);
        result.ArchivedHiddenCount.Should().Be(3);
        // HasMore is page * pageSize < totalCount, not a stored JSON field.
        result.HasMore.Should().BeTrue();
        result.Items.Should().ContainSingle();
        ArchitectureIdentityListItem item = result.Items[0];
        item.ArchitectureId.Should().Be(ArchitectureId);
        item.DisplayName.Should().Be("Payments");
        item.UpdatedUtc.Should().Be(ParseUtc("2026-12-09T22:15:00Z"));
        item.CurrentDraftId.Should().Be(CurrentDraftId);
        item.LatestReviewId.Should().BeNull();
        item.LatestSealedManifestId.Should().BeNull();
        item.DraftCount.Should().Be(2);
        item.ReviewCount.Should().Be(1);
        item.ArchivedUtc.Should().BeNull();
    }

    [Fact]
    public void Deserialize_round_trips_identity_row_and_paging()
    {
        ArchitectureIdentityListPage? result =
            JsonSerializer.Deserialize<ArchitectureIdentityListPage>(PopulatedJson, ContractJson.Default);

        result.Should().NotBeNull();
        string roundTrip = JsonSerializer.Serialize(result, ContractJson.Default);
        ArchitectureIdentityListPage? restored =
            JsonSerializer.Deserialize<ArchitectureIdentityListPage>(roundTrip, ContractJson.Default);

        restored.Should().NotBeNull();
        restored!.TotalCount.Should().Be(result!.TotalCount);
        restored.Page.Should().Be(result.Page);
        restored.PageSize.Should().Be(result.PageSize);
        restored.ArchivedHiddenCount.Should().Be(result.ArchivedHiddenCount);
        restored.HasMore.Should().Be(result.HasMore);
        restored.Items.Should().ContainSingle();
        restored.Items[0].ArchitectureId.Should().Be(result.Items[0].ArchitectureId);
        restored.Items[0].DisplayName.Should().Be(result.Items[0].DisplayName);
        restored.Items[0].UpdatedUtc.Should().Be(result.Items[0].UpdatedUtc);
        restored.Items[0].CurrentDraftId.Should().Be(result.Items[0].CurrentDraftId);
        restored.Items[0].DraftCount.Should().Be(result.Items[0].DraftCount);
    }

    private static DateTime ParseUtc(string value)
    {
        return DateTime.Parse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
    }
}

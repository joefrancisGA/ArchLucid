using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.InfraEvidence;

[Trait("Category", "Unit")]
public sealed class CloudResourceEvidenceFindingStreamPageDeserializationTests
{
    private const string PopulatedJson = """
        {
          "streamKind": "open",
          "streamLabel": "Open findings",
          "page": 2,
          "pageSize": 1,
          "totalCount": 3,
          "hasMore": true,
          "items": [
            {
              "streamKind": "open",
              "streamLabel": "Open findings",
              "id": "finding-1",
              "title": "Public storage",
              "severity": "High",
              "status": "Open"
            },
            {
              "streamKind": "open",
              "streamLabel": "Open findings",
              "id": "finding-2",
              "title": "Missing lock"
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

        CloudResourceEvidenceFindingStreamPage? page =
            JsonSerializer.Deserialize<CloudResourceEvidenceFindingStreamPage>(json, ContractJson.Default);

        page.Should().NotBeNull();
        page!.Items.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_omitted_payload_keeps_empty_text_zero_page_and_empty_items()
    {
        const string json = "{}";

        CloudResourceEvidenceFindingStreamPage? page =
            JsonSerializer.Deserialize<CloudResourceEvidenceFindingStreamPage>(json, ContractJson.Default);

        page.Should().NotBeNull();
        // String initializers stay empty. Omitted numbers stay zero and omitted bool stays false.
        page!.StreamKind.Should().BeEmpty();
        page.StreamLabel.Should().BeEmpty();
        page.Page.Should().Be(0);
        page.PageSize.Should().Be(0);
        page.TotalCount.Should().Be(0);
        page.HasMore.Should().BeFalse();
        page.Items.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_preserves_page_fields_and_item_order()
    {
        CloudResourceEvidenceFindingStreamPage? page =
            JsonSerializer.Deserialize<CloudResourceEvidenceFindingStreamPage>(PopulatedJson, ContractJson.Default);

        page.Should().NotBeNull();
        AssertPopulatedPage(page!);
    }

    [Fact]
    public void Deserialize_round_trips_page_fields_and_items()
    {
        CloudResourceEvidenceFindingStreamPage? page =
            JsonSerializer.Deserialize<CloudResourceEvidenceFindingStreamPage>(PopulatedJson, ContractJson.Default);

        page.Should().NotBeNull();
        string roundTrip = JsonSerializer.Serialize(page, ContractJson.Default);
        CloudResourceEvidenceFindingStreamPage? restored =
            JsonSerializer.Deserialize<CloudResourceEvidenceFindingStreamPage>(roundTrip, ContractJson.Default);

        restored.Should().NotBeNull();
        AssertPopulatedPage(restored!);
        restored.Items.Should().Equal(page!.Items, ItemEquals);
    }

    private static void AssertPopulatedPage(CloudResourceEvidenceFindingStreamPage page)
    {
        page.StreamKind.Should().Be("open");
        page.StreamLabel.Should().Be("Open findings");
        page.Page.Should().Be(2);
        page.PageSize.Should().Be(1);
        page.TotalCount.Should().Be(3);
        page.HasMore.Should().BeTrue();
        page.Items.Should().HaveCount(2);
        AssertItem(page.Items[0], "finding-1", "Public storage", "High", "Open");
        // Omitted nullable severity and status stay null on the second item.
        AssertItem(page.Items[1], "finding-2", "Missing lock", null, null);
    }

    private static void AssertItem(
        CloudResourceEvidenceFindingHubItem item,
        string id,
        string title,
        string? severity,
        string? status)
    {
        item.StreamKind.Should().Be("open");
        item.StreamLabel.Should().Be("Open findings");
        item.Id.Should().Be(id);
        item.Title.Should().Be(title);
        item.Severity.Should().Be(severity);
        item.Status.Should().Be(status);
    }

    private static bool ItemEquals(
        CloudResourceEvidenceFindingHubItem left,
        CloudResourceEvidenceFindingHubItem right)
    {
        return left.StreamKind == right.StreamKind
            && left.StreamLabel == right.StreamLabel
            && left.Id == right.Id
            && left.Title == right.Title
            && left.Severity == right.Severity
            && left.Status == right.Status;
    }
}

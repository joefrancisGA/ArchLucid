using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Drafts;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Drafts;

[Trait("Category", "Unit")]
public sealed class DraftIntakeReaperBatchResultDeserializationTests
{
    private static readonly Guid FirstDraftId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");

    private static readonly Guid SecondDraftId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");

    [Fact]
    public void Deserialize_null_deleted_draft_ids_yields_empty_list_not_null()
    {
        const string json = """
            {
              "deletedDraftIds": null
            }
            """;

        DraftIntakeReaperBatchResult? result =
            JsonSerializer.Deserialize<DraftIntakeReaperBatchResult>(json, ContractJson.Default);

        result.Should().NotBeNull();
        result!.DeletedDraftIds.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_omitted_deleted_draft_ids_yields_empty_list_not_null()
    {
        const string json = "{}";

        DraftIntakeReaperBatchResult? result =
            JsonSerializer.Deserialize<DraftIntakeReaperBatchResult>(json, ContractJson.Default);

        result.Should().NotBeNull();
        result!.DeletedDraftIds.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_preserves_deleted_draft_ids_in_order()
    {
        const string json = """
            {
              "deletedDraftIds": [
                "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
                "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"
              ]
            }
            """;

        DraftIntakeReaperBatchResult? result =
            JsonSerializer.Deserialize<DraftIntakeReaperBatchResult>(json, ContractJson.Default);

        result.Should().NotBeNull();
        result!.DeletedDraftIds.Should().Equal(FirstDraftId, SecondDraftId);
        // DeletedDrafts is JsonIgnore, so the wire payload cannot restore scope rows.
        result.DeletedDrafts.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_round_trips_deleted_draft_ids()
    {
        const string json = """
            {
              "deletedDraftIds": [
                "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
                "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"
              ]
            }
            """;

        DraftIntakeReaperBatchResult? result =
            JsonSerializer.Deserialize<DraftIntakeReaperBatchResult>(json, ContractJson.Default);

        result.Should().NotBeNull();
        string roundTrip = JsonSerializer.Serialize(result, ContractJson.Default);
        DraftIntakeReaperBatchResult? restored =
            JsonSerializer.Deserialize<DraftIntakeReaperBatchResult>(roundTrip, ContractJson.Default);

        restored.Should().NotBeNull();
        restored!.DeletedDraftIds.Should().Equal(result!.DeletedDraftIds);
        restored.DeletedDrafts.Should().BeEmpty();
    }
}

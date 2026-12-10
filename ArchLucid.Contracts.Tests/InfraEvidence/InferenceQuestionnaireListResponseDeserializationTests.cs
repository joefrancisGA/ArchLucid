using System.Globalization;
using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.InfraEvidence;

[Trait("Category", "Unit")]
public sealed class InferenceQuestionnaireListResponseDeserializationTests
{
    private static readonly DateTime FirstCreatedUtc = ParseUtc("2026-12-09T22:15:00Z");

    private static readonly DateTime FirstUpdatedUtc = ParseUtc("2026-12-09T23:40:00Z");

    private static readonly DateTime SecondCreatedUtc = ParseUtc("2026-12-10T01:05:00Z");

    private static readonly DateTime SecondUpdatedUtc = ParseUtc("2026-12-10T01:20:00Z");

    private const string PopulatedJson = """
        {
          "items": [
            {
              "connectionId": "11111111-1111-1111-1111-111111111111",
              "snapshotId": "22222222-2222-2222-2222-222222222222",
              "status": "Proposed",
              "source": "Rule",
              "ruleName": "storage-blob",
              "questionText": "Which account owns this blob?",
              "fromArmId": "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/acct",
              "fromLabel": "acct",
              "fromCloudResourceId": "33333333-3333-3333-3333-333333333333",
              "toHost": "acct.blob.core.windows.net",
              "toCatalog": "blob",
              "settingName": "connectionString",
              "sourceFileFormat": "appsettings",
              "provenanceKind": "OperatorConfirmed",
              "createdUtc": "2026-12-09T22:15:00Z",
              "updatedUtc": "2026-12-09T23:40:00Z"
            },
            {
              "connectionId": "44444444-4444-4444-4444-444444444444",
              "snapshotId": "55555555-5555-5555-5555-555555555555",
              "status": "Open",
              "source": "Catalog",
              "createdUtc": "2026-12-10T01:05:00Z",
              "updatedUtc": "2026-12-10T01:20:00Z"
            }
          ],
          "totalCount": 2,
          "cap": 25,
          "capReached": false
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

        InferenceQuestionnaireListResponse? response =
            JsonSerializer.Deserialize<InferenceQuestionnaireListResponse>(json, ContractJson.Default);

        response.Should().NotBeNull();
        response!.Items.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_omitted_payload_keeps_zero_counts_and_empty_items()
    {
        const string json = "{}";

        InferenceQuestionnaireListResponse? response =
            JsonSerializer.Deserialize<InferenceQuestionnaireListResponse>(json, ContractJson.Default);

        response.Should().NotBeNull();
        // Omitted numbers stay zero and omitted bool stays false. Omitted items never call the init setter.
        response!.Items.Should().NotBeNull().And.BeEmpty();
        response.TotalCount.Should().Be(0);
        response.Cap.Should().Be(0);
        response.CapReached.Should().BeFalse();
    }

    [Fact]
    public void Deserialize_preserves_cap_and_item_order()
    {
        InferenceQuestionnaireListResponse? response =
            JsonSerializer.Deserialize<InferenceQuestionnaireListResponse>(PopulatedJson, ContractJson.Default);

        response.Should().NotBeNull();
        AssertPopulatedResponse(response!);
    }

    [Fact]
    public void Deserialize_round_trips_cap_and_items()
    {
        InferenceQuestionnaireListResponse? response =
            JsonSerializer.Deserialize<InferenceQuestionnaireListResponse>(PopulatedJson, ContractJson.Default);

        response.Should().NotBeNull();
        string roundTrip = JsonSerializer.Serialize(response, ContractJson.Default);
        InferenceQuestionnaireListResponse? restored =
            JsonSerializer.Deserialize<InferenceQuestionnaireListResponse>(roundTrip, ContractJson.Default);

        restored.Should().NotBeNull();
        AssertPopulatedResponse(restored!);
        restored.Items.Should().Equal(response!.Items, ItemEquals);
    }

    private static void AssertPopulatedResponse(InferenceQuestionnaireListResponse response)
    {
        response.TotalCount.Should().Be(2);
        response.Cap.Should().Be(25);
        response.CapReached.Should().BeFalse();
        response.Items.Should().HaveCount(2);
        AssertFirstItem(response.Items[0]);
        AssertSecondItem(response.Items[1]);
    }

    private static void AssertFirstItem(OperatorInferredConnectionResponse item)
    {
        item.ConnectionId.Should().Be(Guid.Parse("11111111-1111-1111-1111-111111111111"));
        item.SnapshotId.Should().Be(Guid.Parse("22222222-2222-2222-2222-222222222222"));
        item.Status.Should().Be("Proposed");
        item.Source.Should().Be("Rule");
        item.RuleName.Should().Be("storage-blob");
        item.QuestionText.Should().Be("Which account owns this blob?");
        item.FromArmId.Should().Be(
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/acct");
        item.FromLabel.Should().Be("acct");
        item.FromCloudResourceId.Should().Be(Guid.Parse("33333333-3333-3333-3333-333333333333"));
        item.ToHost.Should().Be("acct.blob.core.windows.net");
        item.ToCatalog.Should().Be("blob");
        item.ToArmId.Should().BeNull();
        item.ToCloudResourceId.Should().BeNull();
        item.SettingName.Should().Be("connectionString");
        item.SourceFileFormat.Should().Be("appsettings");
        item.ProvenanceKind.Should().Be("OperatorConfirmed");
        // RoundtripKind keeps the Z suffix as UTC, so equality is not a local-kind mismatch.
        item.CreatedUtc.Should().Be(FirstCreatedUtc);
        item.UpdatedUtc.Should().Be(FirstUpdatedUtc);
    }

    private static void AssertSecondItem(OperatorInferredConnectionResponse item)
    {
        item.ConnectionId.Should().Be(Guid.Parse("44444444-4444-4444-4444-444444444444"));
        item.SnapshotId.Should().Be(Guid.Parse("55555555-5555-5555-5555-555555555555"));
        item.Status.Should().Be("Open");
        item.Source.Should().Be("Catalog");
        item.RuleName.Should().BeNull();
        item.QuestionText.Should().BeNull();
        item.FromCloudResourceId.Should().BeNull();
        item.ToHost.Should().BeNull();
        // Omitted provenance stays the initializer, not an empty string.
        item.ProvenanceKind.Should().Be("DeterministicInference");
        item.CreatedUtc.Should().Be(SecondCreatedUtc);
        item.UpdatedUtc.Should().Be(SecondUpdatedUtc);
    }

    private static bool ItemEquals(OperatorInferredConnectionResponse left, OperatorInferredConnectionResponse right)
    {
        return left.ConnectionId == right.ConnectionId
            && left.SnapshotId == right.SnapshotId
            && left.Status == right.Status
            && left.Source == right.Source
            && left.RuleName == right.RuleName
            && left.QuestionText == right.QuestionText
            && left.FromArmId == right.FromArmId
            && left.FromLabel == right.FromLabel
            && left.FromCloudResourceId == right.FromCloudResourceId
            && left.ToHost == right.ToHost
            && left.ToCatalog == right.ToCatalog
            && left.ToArmId == right.ToArmId
            && left.ToCloudResourceId == right.ToCloudResourceId
            && left.SettingName == right.SettingName
            && left.SourceFileFormat == right.SourceFileFormat
            && left.ProvenanceKind == right.ProvenanceKind
            && left.CreatedUtc == right.CreatedUtc
            && left.UpdatedUtc == right.UpdatedUtc;
    }

    private static DateTime ParseUtc(string value)
    {
        return DateTime.Parse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
    }
}

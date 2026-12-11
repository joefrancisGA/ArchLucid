using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.InfraEvidence;

[Trait("Category", "Unit")]
public sealed class SecureNowQuestionResponseDeserializationTests
{
    private static readonly Guid SnapshotId = Guid.Parse("44444444-4444-4444-4444-444444444444");

    private static readonly DateTime ExpirationUtc = new(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);

    private const string ExpiredJson = """
        {
          "snapshotId": "44444444-4444-4444-4444-444444444444",
          "status": "Answered",
          "answerCodes": ["NamePeer", "StandsAlone", "NotSure"],
          "answerCode": "StandsAlone",
          "answerText": "stands alone",
          "evidenceFingerprint": "fixture-fingerprint",
          "expirationUtc": "2026-12-01T12:00:00Z",
          "isExpired": true
        }
        """;

    [Fact]
    public void Deserialize_null_answer_codes_yields_empty_list_not_null()
    {
        string json = $$"""
            {
              "snapshotId": "{{SnapshotId}}",
              "subscriptionId": "sub",
              "resourceId": "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/sa",
              "questionKey": "q1",
              "source": "securenow",
              "scopeKind": "resource",
              "status": "open",
              "questionText": "text",
              "resourceType": "Microsoft.Storage/storageAccounts",
              "resourceName": "sa",
              "reasonText": "reason",
              "sourceLine": "line",
              "answerCodes": null,
              "evidenceFingerprint": "fp",
              "isExpired": false
            }
            """;

        SecureNowQuestionResponse? response =
            JsonSerializer.Deserialize<SecureNowQuestionResponse>(json, ContractJson.Default);

        response.Should().NotBeNull();
        response!.SnapshotId.Should().Be(SnapshotId);
        response.Status.Should().Be("open");
        response.AnswerCodes.Should().NotBeNull().And.BeEmpty();
        response.DispositionId.Should().BeNull();
    }

    [Fact]
    public void Deserialize_expired_answer_preserves_choice_codes_and_evidence_fingerprint()
    {
        SecureNowQuestionResponse? response =
            JsonSerializer.Deserialize<SecureNowQuestionResponse>(ExpiredJson, ContractJson.Default);

        response.Should().NotBeNull();
        AssertExpiredAnswer(response!);
    }

    [Fact]
    public void Deserialize_omitted_payload_keeps_empty_question_defaults()
    {
        const string json = "{}";

        SecureNowQuestionResponse? response =
            JsonSerializer.Deserialize<SecureNowQuestionResponse>(json, ContractJson.Default);

        response.Should().NotBeNull();
        // Omitted properties never call init setters, so field initializers remain.
        response!.DispositionId.Should().BeNull();
        response.SnapshotId.Should().Be(Guid.Empty);
        response.SubscriptionId.Should().BeEmpty();
        response.ResourceId.Should().BeEmpty();
        response.QuestionKey.Should().BeEmpty();
        response.Source.Should().BeEmpty();
        response.ScopeKind.Should().BeEmpty();
        response.Status.Should().BeEmpty();
        response.QuestionText.Should().BeEmpty();
        response.ResourceType.Should().BeEmpty();
        response.ResourceName.Should().BeEmpty();
        response.ReasonText.Should().BeEmpty();
        response.SourceLine.Should().BeEmpty();
        response.AnswerCodes.Should().NotBeNull().And.BeEmpty();
        response.EvidenceFingerprint.Should().BeEmpty();
        response.ExpirationUtc.Should().BeNull();
        response.IsExpired.Should().BeFalse();
        response.AnswerCode.Should().BeNull();
        response.AnswerText.Should().BeNull();
        response.Reason.Should().BeNull();
    }

    [Fact]
    public void Deserialize_round_trips_expired_answer()
    {
        SecureNowQuestionResponse? response =
            JsonSerializer.Deserialize<SecureNowQuestionResponse>(ExpiredJson, ContractJson.Default);

        response.Should().NotBeNull();
        string roundTrip = JsonSerializer.Serialize(response, ContractJson.Default);
        SecureNowQuestionResponse? restored =
            JsonSerializer.Deserialize<SecureNowQuestionResponse>(roundTrip, ContractJson.Default);

        restored.Should().NotBeNull();
        AssertExpiredAnswer(restored!);
    }

    private static void AssertExpiredAnswer(SecureNowQuestionResponse response)
    {
        response.SnapshotId.Should().Be(SnapshotId);
        response.Status.Should().Be("Answered");
        response.AnswerCodes.Should().Equal("NamePeer", "StandsAlone", "NotSure");
        response.AnswerCode.Should().Be("StandsAlone");
        response.AnswerText.Should().Be("stands alone");
        response.EvidenceFingerprint.Should().Be("fixture-fingerprint");
        response.ExpirationUtc.Should().Be(ExpirationUtc);
        response.IsExpired.Should().BeTrue();
        // Omitted nullable disposition and reason stay null.
        response.DispositionId.Should().BeNull();
        response.Reason.Should().BeNull();
    }
}

using System.Globalization;
using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.InfraEvidence;

[Trait("Category", "Unit")]
public sealed class SecureNowQuestionDispositionResponseDeserializationTests
{
    private static readonly Guid DispositionId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    private static readonly Guid SnapshotId = Guid.Parse("33333333-3333-3333-3333-333333333333");

    private static readonly DateTime ExpirationUtc = DateTime.Parse(
        "2026-12-01T00:00:00Z",
        CultureInfo.InvariantCulture,
        DateTimeStyles.RoundtripKind);

    private static readonly DateTime UpdatedUtc = DateTime.Parse(
        "2026-10-01T00:00:00Z",
        CultureInfo.InvariantCulture,
        DateTimeStyles.RoundtripKind);

    private static readonly DateTime OccurredUtc = DateTime.Parse(
        "2026-11-01T00:00:00Z",
        CultureInfo.InvariantCulture,
        DateTimeStyles.RoundtripKind);

    private const string PopulatedJson = """
        {
          "dispositionId": "22222222-2222-2222-2222-222222222222",
          "snapshotId": "33333333-3333-3333-3333-333333333333",
          "subscriptionId": "sub",
          "resourceId": "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/sa",
          "questionKey": "q1",
          "source": "securenow",
          "scopeKind": "resource",
          "status": "answered",
          "reason": "ok",
          "expirationUtc": "2026-12-01T00:00:00Z",
          "isExpired": false,
          "evidenceFingerprint": "fp",
          "actorKey": "actor",
          "updatedUtc": "2026-10-01T00:00:00Z",
          "auditEntries": [
            {
              "action": "answered",
              "actorKey": "actor",
              "occurredUtc": "2026-11-01T00:00:00Z",
              "reason": "ok"
            }
          ]
        }
        """;

    [Fact]
    public void Deserialize_null_audit_entries_yields_empty_list_not_null()
    {
        string json = $$"""
            {
              "dispositionId": "{{DispositionId}}",
              "snapshotId": "{{SnapshotId}}",
              "subscriptionId": "sub",
              "resourceId": "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/sa",
              "questionKey": "q1",
              "source": "securenow",
              "scopeKind": "resource",
              "status": "answered",
              "reason": "ok",
              "expirationUtc": "2026-12-01T00:00:00Z",
              "isExpired": false,
              "evidenceFingerprint": "fp",
              "actorKey": "actor",
              "updatedUtc": "2026-10-01T00:00:00Z",
              "auditEntries": null
            }
            """;

        SecureNowQuestionDispositionResponse? response =
            JsonSerializer.Deserialize<SecureNowQuestionDispositionResponse>(json, ContractJson.Default);

        response.Should().NotBeNull();
        response!.AuditEntries.Should().NotBeNull().And.BeEmpty();
        response.DispositionId.Should().Be(DispositionId);
        response.Status.Should().Be("answered");
    }

    [Fact]
    public void Deserialize_omitted_payload_keeps_empty_disposition_defaults()
    {
        const string json = "{}";

        SecureNowQuestionDispositionResponse? response =
            JsonSerializer.Deserialize<SecureNowQuestionDispositionResponse>(json, ContractJson.Default);

        response.Should().NotBeNull();
        // Omitted properties never call init setters, so field initializers remain.
        response!.DispositionId.Should().Be(Guid.Empty);
        response.SnapshotId.Should().Be(Guid.Empty);
        response.SubscriptionId.Should().BeEmpty();
        response.ResourceId.Should().BeEmpty();
        response.QuestionKey.Should().BeEmpty();
        response.Source.Should().BeEmpty();
        response.ScopeKind.Should().BeEmpty();
        response.Status.Should().BeEmpty();
        response.AnswerCode.Should().BeNull();
        response.AnswerText.Should().BeNull();
        response.Reason.Should().BeEmpty();
        response.ExpirationUtc.Should().Be(default(DateTime));
        response.IsExpired.Should().BeFalse();
        response.EvidenceFingerprint.Should().BeEmpty();
        response.ActorKey.Should().BeEmpty();
        response.UpdatedUtc.Should().Be(default(DateTime));
        response.AuditEntries.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_preserves_disposition_and_audit_entry()
    {
        SecureNowQuestionDispositionResponse? response =
            JsonSerializer.Deserialize<SecureNowQuestionDispositionResponse>(PopulatedJson, ContractJson.Default);

        response.Should().NotBeNull();
        AssertPopulatedDisposition(response!);
    }

    [Fact]
    public void Deserialize_round_trips_question_disposition()
    {
        SecureNowQuestionDispositionResponse? response =
            JsonSerializer.Deserialize<SecureNowQuestionDispositionResponse>(PopulatedJson, ContractJson.Default);

        response.Should().NotBeNull();
        string roundTrip = JsonSerializer.Serialize(response, ContractJson.Default);
        SecureNowQuestionDispositionResponse? restored =
            JsonSerializer.Deserialize<SecureNowQuestionDispositionResponse>(roundTrip, ContractJson.Default);

        restored.Should().NotBeNull();
        AssertPopulatedDisposition(restored!);
    }

    private static void AssertPopulatedDisposition(SecureNowQuestionDispositionResponse response)
    {
        response.DispositionId.Should().Be(DispositionId);
        response.SnapshotId.Should().Be(SnapshotId);
        response.SubscriptionId.Should().Be("sub");
        response.ResourceId.Should().Be("/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/sa");
        response.QuestionKey.Should().Be("q1");
        response.Source.Should().Be("securenow");
        response.ScopeKind.Should().Be("resource");
        response.Status.Should().Be("answered");
        // Omitted nullable answers stay null, and Default omits them on serialize.
        response.AnswerCode.Should().BeNull();
        response.AnswerText.Should().BeNull();
        response.Reason.Should().Be("ok");
        response.ExpirationUtc.Should().Be(ExpirationUtc);
        response.IsExpired.Should().BeFalse();
        response.EvidenceFingerprint.Should().Be("fp");
        response.ActorKey.Should().Be("actor");
        response.UpdatedUtc.Should().Be(UpdatedUtc);
        SecureNowQuestionDispositionAuditResponse audit = response.AuditEntries.Should().ContainSingle().Subject;
        audit.Action.Should().Be("answered");
        audit.ActorKey.Should().Be("actor");
        audit.OccurredUtc.Should().Be(OccurredUtc);
        audit.Reason.Should().Be("ok");
    }
}

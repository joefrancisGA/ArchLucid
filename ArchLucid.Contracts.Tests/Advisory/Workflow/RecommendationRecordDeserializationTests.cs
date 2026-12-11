using System.Globalization;
using System.Text.Json;

using ArchLucid.Contracts.Advisory.Workflow;
using ArchLucid.Contracts.Common;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Advisory.Workflow;

[Trait("Category", "Unit")]
public sealed class RecommendationRecordDeserializationTests
{
    private static readonly Guid RecommendationId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");

    private static readonly Guid TenantId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");

    private static readonly Guid WorkspaceId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");

    private static readonly Guid ProjectId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd");

    private static readonly Guid RunId = Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee");

    private static readonly Guid ComparedToRunId = Guid.Parse("ffffffff-ffff-ffff-ffff-ffffffffffff");

    private static readonly DateTime CreatedUtc = ParseUtc("2026-03-01T12:00:00Z");

    private static readonly DateTime LastUpdatedUtc = ParseUtc("2026-03-02T08:30:00Z");

    private const string IdentityJson = """
              "recommendationId": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
              "tenantId": "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb",
              "workspaceId": "cccccccc-cccc-cccc-cccc-cccccccccccc",
              "projectId": "dddddddd-dddd-dddd-dddd-dddddddddddd",
              "runId": "eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee"
        """;

    private const string PopulatedRecordJson = """
        {
          "recommendationId": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
          "tenantId": "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb",
          "workspaceId": "cccccccc-cccc-cccc-cccc-cccccccccccc",
          "projectId": "dddddddd-dddd-dddd-dddd-dddddddddddd",
          "runId": "eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee",
          "comparedToRunId": "ffffffff-ffff-ffff-ffff-ffffffffffff",
          "title": "Tighten the gate",
          "category": "Quality",
          "rationale": "Rejects are low",
          "suggestedAction": "Raise the floor",
          "urgency": "High",
          "expectedImpact": "Fewer weak drafts",
          "priorityScore": 7,
          "status": "Accepted",
          "createdUtc": "2026-03-01T12:00:00Z",
          "lastUpdatedUtc": "2026-03-02T08:30:00Z",
          "reviewedByUserId": "user-1",
          "reviewedByUserName": "Ada",
          "reviewComment": "Looks right",
          "resolutionRationale": "Accepted in review",
          "supportingFindingIdsJson": "[\"finding-1\"]",
          "supportingDecisionIdsJson": "[\"decision-1\"]",
          "supportingArtifactIdsJson": "[\"artifact-1\"]",
          "sourceEvidenceLinksJson": "[\"evidence-1\"]"
        }
        """;

    [Fact]
    public void Deserialize_null_supporting_json_columns_yields_empty_array_literals_not_null()
    {
        string json = $$"""
            {
              {{IdentityJson}},
              "title": "t",
              "category": "c",
              "rationale": "r",
              "suggestedAction": "a",
              "urgency": "u",
              "expectedImpact": "e",
              "supportingFindingIdsJson": null,
              "supportingDecisionIdsJson": null,
              "supportingArtifactIdsJson": null,
              "sourceEvidenceLinksJson": null
            }
            """;

        RecommendationRecord? record = Deserialize(json);

        record.Should().NotBeNull();
        record!.SupportingFindingIdsJson.Should().Be("[]");
        record.SupportingDecisionIdsJson.Should().Be("[]");
        record.SupportingArtifactIdsJson.Should().Be("[]");
        record.SourceEvidenceLinksJson.Should().Be("[]");
    }

    [Fact]
    public void Deserialize_null_status_yields_proposed_not_null()
    {
        string json = $$"""
            {
              {{IdentityJson}},
              "title": "t",
              "category": "c",
              "rationale": "r",
              "suggestedAction": "a",
              "urgency": "u",
              "expectedImpact": "e",
              "status": null
            }
            """;

        RecommendationRecord? record = Deserialize(json);

        record.Should().NotBeNull();
        record!.Status.Should().Be(RecommendationStatus.Proposed);
    }

    [Fact]
    public void Deserialize_null_title_yields_empty_string_not_null()
    {
        string json = $$"""
            {
              {{IdentityJson}},
              "title": null,
              "category": "c",
              "rationale": "r",
              "suggestedAction": "a",
              "urgency": "u",
              "expectedImpact": "e"
            }
            """;

        RecommendationRecord? record = Deserialize(json);

        record.Should().NotBeNull();
        record!.Title.Should().BeEmpty();
    }

    [Fact]
    public void Deserialize_null_category_and_rationale_yields_empty_strings_not_null()
    {
        string json = $$"""
            {
              {{IdentityJson}},
              "title": "t",
              "category": null,
              "rationale": null,
              "suggestedAction": "a",
              "urgency": "u",
              "expectedImpact": "e"
            }
            """;

        RecommendationRecord? record = Deserialize(json);

        record.Should().NotBeNull();
        record!.Category.Should().BeEmpty();
        record.Rationale.Should().BeEmpty();
    }

    [Fact]
    public void Deserialize_null_remaining_required_strings_yields_empty_strings()
    {
        string json = $$"""
            {
              {{IdentityJson}},
              "title": "t",
              "category": "c",
              "rationale": "r",
              "suggestedAction": null,
              "urgency": null,
              "expectedImpact": null
            }
            """;

        RecommendationRecord? record = Deserialize(json);

        record.Should().NotBeNull();
        record!.SuggestedAction.Should().BeEmpty();
        record.Urgency.Should().BeEmpty();
        record.ExpectedImpact.Should().BeEmpty();
    }

    [Fact]
    public void Deserialize_omitted_record_keeps_initializer_defaults()
    {
        DateTime beforeUtc = DateTime.UtcNow;

        RecommendationRecord? record = Deserialize("{}");

        DateTime afterUtc = DateTime.UtcNow;
        record.Should().NotBeNull();
        record!.RecommendationId.Should().Be(Guid.Empty);
        record.TenantId.Should().Be(Guid.Empty);
        record.WorkspaceId.Should().Be(Guid.Empty);
        record.ProjectId.Should().Be(Guid.Empty);
        record.RunId.Should().Be(Guid.Empty);
        record.ComparedToRunId.Should().BeNull();
        record.Title.Should().BeEmpty();
        record.Category.Should().BeEmpty();
        record.Rationale.Should().BeEmpty();
        record.SuggestedAction.Should().BeEmpty();
        record.Urgency.Should().BeEmpty();
        record.ExpectedImpact.Should().BeEmpty();
        record.PriorityScore.Should().Be(0);
        record.Status.Should().Be(RecommendationStatus.Proposed);
        // Omitted timestamps never call setters. Each is the UTC clock captured while the object is constructed.
        AssertConstructionClock(record.CreatedUtc, beforeUtc, afterUtc);
        AssertConstructionClock(record.LastUpdatedUtc, beforeUtc, afterUtc);
        record.ReviewedByUserId.Should().BeNull();
        record.ReviewedByUserName.Should().BeNull();
        record.ReviewComment.Should().BeNull();
        record.ResolutionRationale.Should().BeNull();
        record.SupportingFindingIdsJson.Should().Be("[]");
        record.SupportingDecisionIdsJson.Should().Be("[]");
        record.SupportingArtifactIdsJson.Should().Be("[]");
        record.SourceEvidenceLinksJson.Should().Be("[]");
    }

    [Fact]
    public void Deserialize_round_trips_populated_record()
    {
        RecommendationRecord? record = Deserialize(PopulatedRecordJson);

        record.Should().NotBeNull();
        string roundTrip = JsonSerializer.Serialize(record, ContractJson.Default);
        RecommendationRecord? restored = Deserialize(roundTrip);

        restored.Should().NotBeNull();
        restored!.RecommendationId.Should().Be(RecommendationId);
        restored.TenantId.Should().Be(TenantId);
        restored.WorkspaceId.Should().Be(WorkspaceId);
        restored.ProjectId.Should().Be(ProjectId);
        restored.RunId.Should().Be(RunId);
        restored.ComparedToRunId.Should().Be(ComparedToRunId);
        restored.Title.Should().Be("Tighten the gate");
        restored.Category.Should().Be("Quality");
        restored.Rationale.Should().Be("Rejects are low");
        restored.SuggestedAction.Should().Be("Raise the floor");
        restored.Urgency.Should().Be("High");
        restored.ExpectedImpact.Should().Be("Fewer weak drafts");
        restored.PriorityScore.Should().Be(7);
        restored.Status.Should().Be(RecommendationStatus.Accepted);
        // RoundtripKind keeps the Z suffix as UTC, so equality is not a local-kind mismatch.
        restored.CreatedUtc.Should().Be(CreatedUtc);
        restored.LastUpdatedUtc.Should().Be(LastUpdatedUtc);
        restored.ReviewedByUserId.Should().Be("user-1");
        restored.ReviewedByUserName.Should().Be("Ada");
        restored.ReviewComment.Should().Be("Looks right");
        restored.ResolutionRationale.Should().Be("Accepted in review");
        restored.SupportingFindingIdsJson.Should().Be("[\"finding-1\"]");
        restored.SupportingDecisionIdsJson.Should().Be("[\"decision-1\"]");
        restored.SupportingArtifactIdsJson.Should().Be("[\"artifact-1\"]");
        restored.SourceEvidenceLinksJson.Should().Be("[\"evidence-1\"]");
    }

    private static RecommendationRecord? Deserialize(string json)
    {
        return JsonSerializer.Deserialize<RecommendationRecord>(json, ContractJson.Default);
    }

    private static void AssertConstructionClock(DateTime value, DateTime beforeUtc, DateTime afterUtc)
    {
        value.Kind.Should().Be(DateTimeKind.Utc);
        value.Should().BeOnOrAfter(beforeUtc.AddSeconds(-2));
        value.Should().BeOnOrBefore(afterUtc.AddSeconds(2));
    }

    private static DateTime ParseUtc(string value)
    {
        return DateTime.Parse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
    }
}

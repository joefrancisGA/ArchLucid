using System.Globalization;
using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.InfraEvidence;

[Trait("Category", "Unit")]
public sealed class CloudResourceAuditLineageLinkDeserializationTests
{
    private static readonly DateTime FirstSnapshotCreatedUtc = ParseUtc("2026-12-09T22:15:00Z");

    private static readonly DateTime SecondSnapshotCreatedUtc = ParseUtc("2026-12-10T01:05:00Z");

    private const string PopulatedJson = """
        {
          "available": true,
          "relativePath": "evidence/audit/lineage.json",
          "degradedReason": "snapshot index lag",
          "assessmentId": "11111111-1111-1111-1111-111111111111",
          "auditEvidenceSnapshotId": "22222222-2222-2222-2222-222222222222",
          "controlId": "33333333-3333-3333-3333-333333333333",
          "controlNumber": "AC-2",
          "controlTitle": "Account Management",
          "matches": [
            {
              "assessmentId": "11111111-1111-1111-1111-111111111111",
              "auditEvidenceSnapshotId": "22222222-2222-2222-2222-222222222222",
              "controlId": "33333333-3333-3333-3333-333333333333",
              "controlNumber": "AC-2",
              "controlTitle": "Account Management",
              "snapshotCreatedUtc": "2026-12-09T22:15:00Z"
            },
            {
              "assessmentId": "44444444-4444-4444-4444-444444444444",
              "auditEvidenceSnapshotId": "55555555-5555-5555-5555-555555555555",
              "controlId": "66666666-6666-6666-6666-666666666666",
              "controlNumber": "AC-3",
              "controlTitle": "Access Enforcement",
              "snapshotCreatedUtc": "2026-12-10T01:05:00Z"
            }
          ]
        }
        """;

    [Fact]
    public void Deserialize_null_matches_yields_empty_list_not_null()
    {
        const string json = """
            {
              "matches": null
            }
            """;

        CloudResourceAuditLineageLink? link =
            JsonSerializer.Deserialize<CloudResourceAuditLineageLink>(json, ContractJson.Default);

        link.Should().NotBeNull();
        link!.Matches.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_omitted_payload_keeps_false_nulls_and_empty_matches()
    {
        const string json = "{}";

        CloudResourceAuditLineageLink? link =
            JsonSerializer.Deserialize<CloudResourceAuditLineageLink>(json, ContractJson.Default);

        link.Should().NotBeNull();
        // Omitted bool stays false. Omitted nullable strings and Guids stay null.
        link!.Available.Should().BeFalse();
        link.RelativePath.Should().BeNull();
        link.DegradedReason.Should().BeNull();
        link.AssessmentId.Should().BeNull();
        link.AuditEvidenceSnapshotId.Should().BeNull();
        link.ControlId.Should().BeNull();
        link.ControlNumber.Should().BeNull();
        link.ControlTitle.Should().BeNull();
        link.Matches.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_preserves_link_fields_and_match_order()
    {
        CloudResourceAuditLineageLink? link =
            JsonSerializer.Deserialize<CloudResourceAuditLineageLink>(PopulatedJson, ContractJson.Default);

        link.Should().NotBeNull();
        AssertPopulatedLink(link!);
    }

    [Fact]
    public void Deserialize_round_trips_link_fields_and_matches()
    {
        CloudResourceAuditLineageLink? link =
            JsonSerializer.Deserialize<CloudResourceAuditLineageLink>(PopulatedJson, ContractJson.Default);

        link.Should().NotBeNull();
        string roundTrip = JsonSerializer.Serialize(link, ContractJson.Default);
        CloudResourceAuditLineageLink? restored =
            JsonSerializer.Deserialize<CloudResourceAuditLineageLink>(roundTrip, ContractJson.Default);

        restored.Should().NotBeNull();
        AssertPopulatedLink(restored!);
        restored.Matches.Should().Equal(link!.Matches, MatchEquals);
    }

    private static void AssertPopulatedLink(CloudResourceAuditLineageLink link)
    {
        link.Available.Should().BeTrue();
        link.RelativePath.Should().Be("evidence/audit/lineage.json");
        link.DegradedReason.Should().Be("snapshot index lag");
        link.AssessmentId.Should().Be(Guid.Parse("11111111-1111-1111-1111-111111111111"));
        link.AuditEvidenceSnapshotId.Should().Be(Guid.Parse("22222222-2222-2222-2222-222222222222"));
        link.ControlId.Should().Be(Guid.Parse("33333333-3333-3333-3333-333333333333"));
        link.ControlNumber.Should().Be("AC-2");
        link.ControlTitle.Should().Be("Account Management");
        link.Matches.Should().HaveCount(2);
        AssertMatch(
            link.Matches[0],
            "11111111-1111-1111-1111-111111111111",
            "22222222-2222-2222-2222-222222222222",
            "33333333-3333-3333-3333-333333333333",
            "AC-2",
            "Account Management",
            FirstSnapshotCreatedUtc);
        AssertMatch(
            link.Matches[1],
            "44444444-4444-4444-4444-444444444444",
            "55555555-5555-5555-5555-555555555555",
            "66666666-6666-6666-6666-666666666666",
            "AC-3",
            "Access Enforcement",
            SecondSnapshotCreatedUtc);
    }

    private static void AssertMatch(
        CloudResourceAuditLineageMatch match,
        string assessmentId,
        string auditEvidenceSnapshotId,
        string controlId,
        string controlNumber,
        string controlTitle,
        DateTime snapshotCreatedUtc)
    {
        match.AssessmentId.Should().Be(Guid.Parse(assessmentId));
        match.AuditEvidenceSnapshotId.Should().Be(Guid.Parse(auditEvidenceSnapshotId));
        match.ControlId.Should().Be(Guid.Parse(controlId));
        match.ControlNumber.Should().Be(controlNumber);
        match.ControlTitle.Should().Be(controlTitle);
        // RoundtripKind keeps the Z suffix as UTC, so equality is not a local-kind mismatch.
        match.SnapshotCreatedUtc.Should().Be(snapshotCreatedUtc);
    }

    private static bool MatchEquals(CloudResourceAuditLineageMatch left, CloudResourceAuditLineageMatch right)
    {
        return left.AssessmentId == right.AssessmentId
            && left.AuditEvidenceSnapshotId == right.AuditEvidenceSnapshotId
            && left.ControlId == right.ControlId
            && left.ControlNumber == right.ControlNumber
            && left.ControlTitle == right.ControlTitle
            && left.SnapshotCreatedUtc == right.SnapshotCreatedUtc;
    }

    private static DateTime ParseUtc(string value)
    {
        return DateTime.Parse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
    }
}

using System.Globalization;
using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Governance.Coverage;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Governance.Coverage;

[Trait("Category", "Unit")]
public sealed class CoverageAssignmentsDeserializationTests
{
    [Fact]
    public void Deserialize_null_assignments_on_preview_result_yields_empty_list_not_null()
    {
        const string json = """
            {
              "focusedPilotModeEnabled": false,
              "summaryLine": "preview",
              "providerNeutralBaselineCount": 0,
              "organizationRequiredCount": 0,
              "platformOverlayCount": 0,
              "contextualRecommendedCount": 0,
              "additionalOptionalCount": 0,
              "assignments": null
            }
            """;

        CoveragePreviewResult? result =
            JsonSerializer.Deserialize<CoveragePreviewResult>(json, ContractJson.Default);

        result.Should().NotBeNull();
        result!.Assignments.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_null_assignments_on_summary_yields_empty_list_not_null()
    {
        const string json = """
            {
              "legacyCoverageNotRecorded": false,
              "providerNeutralBaselineCount": 0,
              "organizationRequiredCount": 0,
              "platformOverlayCount": 0,
              "contextualRecommendedCount": 0,
              "additionalOptionalCount": 0,
              "assignments": null
            }
            """;

        CoverageSummary? summary =
            JsonSerializer.Deserialize<CoverageSummary>(json, ContractJson.Default);

        summary.Should().NotBeNull();
        summary!.Assignments.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_null_entries_on_acknowledged_coverage_document_yields_empty_list_not_null()
    {
        const string json = """
            {
              "evaluationVersion": "acknowledged-coverage-v1",
              "acknowledgedUtc": "2026-10-29T12:00:00Z",
              "actorUserId": "operator",
              "entries": null
            }
            """;

        RunAcknowledgedCoverageDocument? document =
            JsonSerializer.Deserialize<RunAcknowledgedCoverageDocument>(json, ContractJson.Default);

        document.Should().NotBeNull();
        document!.Entries.Should().NotBeNull().And.BeEmpty();
        document.ActorUserId.Should().Be("operator");
    }

    [Fact]
    public void Deserialize_omitted_assignments_preserves_preview_summary_line()
    {
        const string json = """
            {
              "focusedPilotModeEnabled": true,
              "summaryLine": "Focused pilot",
              "providerNeutralBaselineCount": 1
            }
            """;

        CoveragePreviewResult? result =
            JsonSerializer.Deserialize<CoveragePreviewResult>(json, ContractJson.Default);

        result.Should().NotBeNull();
        result!.FocusedPilotModeEnabled.Should().BeTrue();
        result.SummaryLine.Should().Be("Focused pilot");
        result.ProviderNeutralBaselineCount.Should().Be(1);
        result.Assignments.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_round_trips_preview_assignment_and_acknowledgement_entry()
    {
        const string previewJson = """
            {
              "summaryLine": "Baseline plus security",
              "assignments": [
                {
                  "policyPackId": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
                  "policyPackDisplayName": "Baseline",
                  "policyPackVersion": "2.1.0",
                  "coverageType": 0,
                  "selectionState": 0,
                  "includedInRunEvaluation": true,
                  "evaluationVersion": "coverage-v1"
                }
              ]
            }
            """;

        CoveragePreviewResult? preview =
            JsonSerializer.Deserialize<CoveragePreviewResult>(previewJson, ContractJson.Default);

        preview.Should().NotBeNull();
        preview!.Assignments.Should().ContainSingle();
        preview.Assignments[0].PolicyPackDisplayName.Should().Be("Baseline");
        preview.Assignments[0].CoverageType.Should().Be(CoverageType.ProviderNeutralBaseline);
        preview.Assignments[0].SelectionState.Should().Be(CoverageSelectionState.AlwaysActive);
        preview.Assignments[0].IncludedInRunEvaluation.Should().BeTrue();

        const string acknowledgementJson = """
            {
              "evaluationVersion": "acknowledged-coverage-v1",
              "acknowledgedUtc": "2026-11-01T09:30:00Z",
              "actorUserId": "operator",
              "entries": [
                {
                  "policyPackId": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
                  "excluded": true,
                  "exclusionReason": "Outside focused pilot"
                }
              ]
            }
            """;

        RunAcknowledgedCoverageDocument? document =
            JsonSerializer.Deserialize<RunAcknowledgedCoverageDocument>(acknowledgementJson, ContractJson.Default);

        document.Should().NotBeNull();
        DateTime expectedAcknowledgedUtc = DateTime.Parse(
            "2026-11-01T09:30:00Z",
            CultureInfo.InvariantCulture,
            DateTimeStyles.RoundtripKind);
        document!.AcknowledgedUtc.Should().Be(expectedAcknowledgedUtc);
        document.Entries.Should().ContainSingle();
        document.Entries[0].Excluded.Should().BeTrue();
        document.Entries[0].ExclusionReason.Should().Be("Outside focused pilot");

        string roundTrip = JsonSerializer.Serialize(document, ContractJson.Default);
        RunAcknowledgedCoverageDocument? restored =
            JsonSerializer.Deserialize<RunAcknowledgedCoverageDocument>(roundTrip, ContractJson.Default);

        restored.Should().NotBeNull();
        restored!.Entries.Should().ContainSingle();
        restored.Entries[0].PolicyPackId.Should().Be(document.Entries[0].PolicyPackId);
        restored.ActorUserId.Should().Be("operator");
    }
}
using System.Globalization;
using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Governance;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Governance;

[Trait("Category", "Unit")]
public sealed class ArchitectureDecisionRegisterEntryDeserializationTests
{
    [Fact]
    public void Deserialize_null_supporting_finding_ids_yields_empty_list_not_null()
    {
        const string json = """
            {
              "supportingFindingIds": null
            }
            """;

        ArchitectureDecisionRegisterEntry? result =
            JsonSerializer.Deserialize<ArchitectureDecisionRegisterEntry>(json, ContractJson.Default);

        result.Should().NotBeNull();
        result!.SupportingFindingIds.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_null_temporally_held_supporting_finding_ids_yields_empty_list_not_null()
    {
        const string json = """
            {
              "temporallyHeldSupportingFindingIds": null
            }
            """;

        ArchitectureDecisionRegisterEntry? result =
            JsonSerializer.Deserialize<ArchitectureDecisionRegisterEntry>(json, ContractJson.Default);

        result.Should().NotBeNull();
        result!.TemporallyHeldSupportingFindingIds.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_both_null_finding_id_lists_with_default_serializer_yields_empty_lists()
    {
        const string json = """
            {
              "supportingFindingIds": null,
              "temporallyHeldSupportingFindingIds": null
            }
            """;

        ArchitectureDecisionRegisterEntry? result =
            JsonSerializer.Deserialize<ArchitectureDecisionRegisterEntry>(json, ContractJson.Default);

        result.Should().NotBeNull();
        result!.SupportingFindingIds.Should().NotBeNull().And.BeEmpty();
        result.TemporallyHeldSupportingFindingIds.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_omitted_finding_id_lists_preserve_decision_identity()
    {
        const string json = """
            {
              "decisionId": "adr-014",
              "manifestId": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
              "runId": "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb",
              "category": "Security",
              "title": "Keep private endpoints",
              "selectedOption": "Private endpoint",
              "rationale": "Buyer data stays on the private path.",
              "recordedAtUtc": "2026-09-01T12:00:00Z"
            }
            """;

        ArchitectureDecisionRegisterEntry? result =
            JsonSerializer.Deserialize<ArchitectureDecisionRegisterEntry>(json, ContractJson.Default);

        result.Should().NotBeNull();
        DateTimeOffset expectedRecordedAt = DateTimeOffset.Parse(
            "2026-09-01T12:00:00Z",
            CultureInfo.InvariantCulture,
            DateTimeStyles.RoundtripKind);
        result!.DecisionId.Should().Be("adr-014");
        result.Title.Should().Be("Keep private endpoints");
        result.RecordedAtUtc.Should().Be(expectedRecordedAt);
        result.SupportingFindingIds.Should().NotBeNull().And.BeEmpty();
        result.TemporallyHeldSupportingFindingIds.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_round_trips_supporting_and_temporally_held_finding_ids()
    {
        const string json = """
            {
              "decisionId": "adr-015",
              "title": "Accept residual risk",
              "selectedOption": "Accept",
              "rationale": "Compensating control is in place.",
              "confidence": 0.8,
              "confidenceSource": "Evidence",
              "buyerConfidenceSource": "Evidence-backed",
              "recordedAtUtc": "2026-09-02T08:15:00Z",
              "supportingFindingIds": [ "f-1", "f-2" ],
              "temporallyHeldSupportingFindingIds": [ "f-2" ]
            }
            """;

        ArchitectureDecisionRegisterEntry? result =
            JsonSerializer.Deserialize<ArchitectureDecisionRegisterEntry>(json, ContractJson.Default);

        result.Should().NotBeNull();
        result!.SupportingFindingIds.Should().Equal("f-1", "f-2");
        result.TemporallyHeldSupportingFindingIds.Should().Equal("f-2");
        result.Confidence.Should().Be(0.8);
        result.BuyerConfidenceSource.Should().Be("Evidence-backed");

        string roundTrip = JsonSerializer.Serialize(result, ContractJson.Default);
        ArchitectureDecisionRegisterEntry? restored =
            JsonSerializer.Deserialize<ArchitectureDecisionRegisterEntry>(roundTrip, ContractJson.Default);

        restored.Should().NotBeNull();
        restored!.DecisionId.Should().Be(result.DecisionId);
        restored.SupportingFindingIds.Should().Equal(result.SupportingFindingIds);
        restored.TemporallyHeldSupportingFindingIds.Should().Equal(result.TemporallyHeldSupportingFindingIds);
        restored.Confidence.Should().Be(result.Confidence);
    }
}
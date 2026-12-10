using System.Globalization;
using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Governance.Resolution;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Governance;

[Trait("Category", "Unit")]
public sealed class CommittedReviewStandardsSnapshotDescriptorDeserializationTests
{
    [Fact]
    public void Deserialize_null_list_properties_yields_empty_lists_not_null()
    {
        const string json = """
            {
              "policyReferences": null,
              "reviewedQualityDimensions": null
            }
            """;

        CommittedReviewStandardsSnapshotDescriptor? result =
            JsonSerializer.Deserialize<CommittedReviewStandardsSnapshotDescriptor>(json, ContractJson.Default);

        result.Should().NotBeNull();
        result!.PolicyReferences.Should().NotBeNull().And.BeEmpty();
        result.ReviewedQualityDimensions.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_omitted_lists_default_to_empty_and_preserves_review_bar_metadata()
    {
        const string json = """
            {
              "generatedUtc": "2026-05-01T09:00:00Z",
              "focusedPilotModeEnabled": true,
              "cloudProvider": "Azure"
            }
            """;

        CommittedReviewStandardsSnapshotDescriptor? result =
            JsonSerializer.Deserialize<CommittedReviewStandardsSnapshotDescriptor>(json, ContractJson.Default);

        result.Should().NotBeNull();
        DateTime expectedGeneratedUtc = DateTime.ParseExact(
            "2026-05-01T09:00:00Z",
            "yyyy-MM-dd'T'HH:mm:ss'Z'",
            CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal);
        result!.GeneratedUtc.Should().Be(expectedGeneratedUtc);
        result.FocusedPilotModeEnabled.Should().BeTrue();
        result.CloudProvider.Should().Be("Azure");
        result.PolicyReferences.Should().NotBeNull().And.BeEmpty();
        result.ReviewedQualityDimensions.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_round_trips_policy_references_and_reviewed_dimensions()
    {
        const string json = """
            {
              "generatedUtc": "2026-06-02T15:30:00Z",
              "policyReferences": [ "pack:baseline", "focused-pilot" ],
              "focusedPilotModeEnabled": true,
              "cloudProvider": "Azure",
              "reviewedQualityDimensions": [ "Security", "Reliability" ]
            }
            """;

        CommittedReviewStandardsSnapshotDescriptor? result =
            JsonSerializer.Deserialize<CommittedReviewStandardsSnapshotDescriptor>(json, ContractJson.Default);

        result.Should().NotBeNull();
        result!.PolicyReferences.Should().Equal("pack:baseline", "focused-pilot");
        result.ReviewedQualityDimensions.Should().Equal("Security", "Reliability");

        string roundTrip = JsonSerializer.Serialize(result, ContractJson.Default);
        CommittedReviewStandardsSnapshotDescriptor? restored =
            JsonSerializer.Deserialize<CommittedReviewStandardsSnapshotDescriptor>(roundTrip, ContractJson.Default);

        restored.Should().NotBeNull();
        restored!.PolicyReferences.Should().Equal(result.PolicyReferences);
        restored.ReviewedQualityDimensions.Should().Equal(result.ReviewedQualityDimensions);
        restored.FocusedPilotModeEnabled.Should().BeTrue();
        restored.CloudProvider.Should().Be("Azure");
    }
}

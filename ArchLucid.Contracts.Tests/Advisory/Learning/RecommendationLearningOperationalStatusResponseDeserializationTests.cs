using System.Globalization;
using System.Text.Json;

using ArchLucid.Contracts.Advisory.Learning;
using ArchLucid.Contracts.Common;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Advisory.Learning;

[Trait("Category", "Unit")]
public sealed class RecommendationLearningOperationalStatusResponseDeserializationTests
{
    private static readonly Guid TenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    private static readonly Guid WorkspaceId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    private static readonly Guid ProjectId = Guid.Parse("33333333-3333-3333-3333-333333333333");

    private static readonly Guid ProfileId = Guid.Parse("44444444-4444-4444-4444-444444444444");

    private static readonly DateTime OldestEligibleOutcomeUtc = ParseUtc("2026-01-15T00:00:00Z");

    private static readonly DateTime NewestEligibleOutcomeUtc = ParseUtc("2026-02-28T00:00:00Z");

    private static readonly DateTime LastAttemptedBuildUtc = ParseUtc("2026-03-01T11:00:00Z");

    private static readonly DateTime GeneratedUtc = ParseUtc("2026-03-01T12:00:00Z");

    private static readonly DateTime LastActivatedUtc = ParseUtc("2026-03-01T12:05:00Z");

    private static readonly DateTime SourceDataStartUtc = ParseUtc("2026-01-01T00:00:00Z");

    private static readonly DateTime SourceDataEndUtc = ParseUtc("2026-02-28T00:00:00Z");

    private const string PopulatedStatusJson = """
        {
          "tenantId": "11111111-1111-1111-1111-111111111111",
          "workspaceId": "22222222-2222-2222-2222-222222222222",
          "projectId": "33333333-3333-3333-3333-333333333333",
          "environmentName": "prod",
          "scopeLabel": "Payments / Checkout",
          "profileState": 2,
          "eligibleOutcomeCount": 12,
          "proposedOutcomeCount": 3,
          "minimumRequiredOutcomes": 4,
          "rebuildBatchCap": 100,
          "oldestEligibleOutcomeUtc": "2026-01-15T00:00:00Z",
          "newestEligibleOutcomeUtc": "2026-02-28T00:00:00Z",
          "lastAttemptedBuildUtc": "2026-03-01T11:00:00Z",
          "lastBuildResult": "Succeeded",
          "eligibility": {
            "accepted": 8,
            "rejected": 1,
            "deferred": 2,
            "implemented": 4,
            "proposedExcluded": 3,
            "truncatedByBatchCap": 1
          },
          "activeProfile": {
            "profileId": "44444444-4444-4444-4444-444444444444",
            "generatedUtc": "2026-03-01T12:00:00Z",
            "outcomeCount": 12,
            "algorithmVersion": "recommendation-ranking-v1",
            "profileChecksum": "abc123",
            "status": "Active",
            "scopeLabel": "Payments / Checkout",
            "featureSchemaVersion": "outcome-stats-v1",
            "createdBy": "operator",
            "buildSource": "historical-outcomes",
            "lastActivatedUtc": "2026-03-01T12:05:00Z",
            "eligibleOutcomeCount": 12,
            "excludedOutcomeCount": 4,
            "sourceDataStartUtc": "2026-01-01T00:00:00Z",
            "sourceDataEndUtc": "2026-02-28T00:00:00Z",
            "buildDurationMs": 850,
            "storageLocation": "dbo.RecommendationLearningProfiles",
            "lastValidationResult": "Pass"
          }
        }
        """;

    [Fact]
    public void Deserialize_null_eligibility_yields_non_null_eligibility_not_null()
    {
        const string json = """
            {
              "eligibility": null
            }
            """;

        RecommendationLearningOperationalStatusResponse? status =
            JsonSerializer.Deserialize<RecommendationLearningOperationalStatusResponse>(json, ContractJson.Default);

        status.Should().NotBeNull();
        // The setter replaces an explicit null with a new breakdown, so the caller never sees null.
        status!.Eligibility.Should().NotBeNull();
        AssertZeroEligibility(status.Eligibility);
    }

    [Fact]
    public void Deserialize_null_active_profile_remains_null()
    {
        const string json = """
            {
              "eligibility": {},
              "activeProfile": null
            }
            """;

        RecommendationLearningOperationalStatusResponse? status =
            JsonSerializer.Deserialize<RecommendationLearningOperationalStatusResponse>(json, ContractJson.Default);

        status.Should().NotBeNull();
        status!.ActiveProfile.Should().BeNull();
        status.Eligibility.Should().NotBeNull();
        AssertZeroEligibility(status.Eligibility);
    }

    [Fact]
    public void Deserialize_omitted_status_keeps_initializer_defaults()
    {
        const string json = "{}";

        RecommendationLearningOperationalStatusResponse? status =
            JsonSerializer.Deserialize<RecommendationLearningOperationalStatusResponse>(json, ContractJson.Default);

        status.Should().NotBeNull();
        status!.TenantId.Should().Be(Guid.Empty);
        status.WorkspaceId.Should().Be(Guid.Empty);
        status.ProjectId.Should().Be(Guid.Empty);
        status.EnvironmentName.Should().BeEmpty();
        status.ScopeLabel.Should().Be("Tenant / Workspace / Project");
        status.ProfileState.Should().Be(RecommendationLearningProfileState.NotBuilt);
        status.EligibleOutcomeCount.Should().Be(0);
        status.ProposedOutcomeCount.Should().Be(0);
        status.MinimumRequiredOutcomes.Should().Be(RecommendationLearningAlgorithmVersions.MinimumEligibleOutcomes);
        status.RebuildBatchCap.Should().Be(RecommendationLearningAlgorithmVersions.RebuildBatchCap);
        status.OldestEligibleOutcomeUtc.Should().BeNull();
        status.NewestEligibleOutcomeUtc.Should().BeNull();
        status.LastAttemptedBuildUtc.Should().BeNull();
        status.LastBuildResult.Should().BeNull();
        status.BlockingReason.Should().BeNull();
        status.ActiveProfile.Should().BeNull();
        // An omitted property never calls the setter. The field initializer is what keeps eligibility non-null.
        status.Eligibility.Should().NotBeNull();
        AssertZeroEligibility(status.Eligibility);
    }

    [Fact]
    public void Deserialize_empty_active_profile_keeps_metadata_initializers()
    {
        const string json = """
            {
              "activeProfile": {}
            }
            """;

        RecommendationLearningOperationalStatusResponse? status =
            JsonSerializer.Deserialize<RecommendationLearningOperationalStatusResponse>(json, ContractJson.Default);

        status.Should().NotBeNull();
        RecommendationLearningProfileMetadataResponse? profile = status!.ActiveProfile;
        profile.Should().NotBeNull();
        profile!.ProfileId.Should().Be(Guid.Empty);
        profile.GeneratedUtc.Should().Be(default);
        profile.OutcomeCount.Should().Be(0);
        profile.AlgorithmVersion.Should().Be(RecommendationLearningAlgorithmVersions.V1);
        profile.ProfileChecksum.Should().BeEmpty();
        profile.Status.Should().Be("Active");
        profile.ScopeLabel.Should().Be("Tenant / Workspace / Project");
        profile.FeatureSchemaVersion.Should().Be(RecommendationLearningAlgorithmVersions.FeatureSchemaVersion);
        profile.CreatedBy.Should().BeNull();
        profile.BuildSource.Should().Be("historical-outcomes");
        profile.LastActivatedUtc.Should().BeNull();
        profile.EligibleOutcomeCount.Should().Be(0);
        profile.ExcludedOutcomeCount.Should().Be(0);
        profile.SourceDataStartUtc.Should().BeNull();
        profile.SourceDataEndUtc.Should().BeNull();
        profile.BuildDurationMs.Should().BeNull();
        profile.StorageLocation.Should().Be("dbo.RecommendationLearningProfiles");
        profile.LastValidationResult.Should().BeNull();
    }

    [Fact]
    public void Deserialize_round_trips_populated_status()
    {
        RecommendationLearningOperationalStatusResponse? status =
            JsonSerializer.Deserialize<RecommendationLearningOperationalStatusResponse>(
                PopulatedStatusJson,
                ContractJson.Default);

        status.Should().NotBeNull();
        string roundTrip = JsonSerializer.Serialize(status, ContractJson.Default);
        RecommendationLearningOperationalStatusResponse? restored =
            JsonSerializer.Deserialize<RecommendationLearningOperationalStatusResponse>(roundTrip, ContractJson.Default);

        restored.Should().NotBeNull();
        AssertPopulatedStatus(restored!);
    }

    private static void AssertPopulatedStatus(RecommendationLearningOperationalStatusResponse status)
    {
        status.TenantId.Should().Be(TenantId);
        status.WorkspaceId.Should().Be(WorkspaceId);
        status.ProjectId.Should().Be(ProjectId);
        status.EnvironmentName.Should().Be("prod");
        status.ScopeLabel.Should().Be("Payments / Checkout");
        // Default has no string-enum converter for this type, so the wire value is the numeric ordinal.
        status.ProfileState.Should().Be(RecommendationLearningProfileState.Active);
        status.EligibleOutcomeCount.Should().Be(12);
        status.ProposedOutcomeCount.Should().Be(3);
        status.MinimumRequiredOutcomes.Should().Be(4);
        status.RebuildBatchCap.Should().Be(100);
        // RoundtripKind keeps the Z suffix as UTC, so equality is not a local-kind mismatch.
        status.OldestEligibleOutcomeUtc.Should().Be(OldestEligibleOutcomeUtc);
        status.NewestEligibleOutcomeUtc.Should().Be(NewestEligibleOutcomeUtc);
        status.LastAttemptedBuildUtc.Should().Be(LastAttemptedBuildUtc);
        status.LastBuildResult.Should().Be("Succeeded");
        status.BlockingReason.Should().BeNull();
        status.Eligibility.Accepted.Should().Be(8);
        status.Eligibility.Rejected.Should().Be(1);
        status.Eligibility.Deferred.Should().Be(2);
        status.Eligibility.Implemented.Should().Be(4);
        status.Eligibility.ProposedExcluded.Should().Be(3);
        status.Eligibility.TruncatedByBatchCap.Should().Be(1);

        RecommendationLearningProfileMetadataResponse? profile = status.ActiveProfile;
        profile.Should().NotBeNull();
        profile!.ProfileId.Should().Be(ProfileId);
        profile.GeneratedUtc.Should().Be(GeneratedUtc);
        profile.OutcomeCount.Should().Be(12);
        profile.AlgorithmVersion.Should().Be(RecommendationLearningAlgorithmVersions.V1);
        profile.ProfileChecksum.Should().Be("abc123");
        profile.Status.Should().Be("Active");
        profile.ScopeLabel.Should().Be("Payments / Checkout");
        profile.FeatureSchemaVersion.Should().Be(RecommendationLearningAlgorithmVersions.FeatureSchemaVersion);
        profile.CreatedBy.Should().Be("operator");
        profile.BuildSource.Should().Be("historical-outcomes");
        profile.LastActivatedUtc.Should().Be(LastActivatedUtc);
        profile.EligibleOutcomeCount.Should().Be(12);
        profile.ExcludedOutcomeCount.Should().Be(4);
        profile.SourceDataStartUtc.Should().Be(SourceDataStartUtc);
        profile.SourceDataEndUtc.Should().Be(SourceDataEndUtc);
        profile.BuildDurationMs.Should().Be(850);
        profile.StorageLocation.Should().Be("dbo.RecommendationLearningProfiles");
        profile.LastValidationResult.Should().Be("Pass");
    }

    private static void AssertZeroEligibility(RecommendationLearningOutcomeEligibilityBreakdown eligibility)
    {
        eligibility.Accepted.Should().Be(0);
        eligibility.Rejected.Should().Be(0);
        eligibility.Deferred.Should().Be(0);
        eligibility.Implemented.Should().Be(0);
        eligibility.ProposedExcluded.Should().Be(0);
        eligibility.TruncatedByBatchCap.Should().Be(0);
    }

    private static DateTime ParseUtc(string value)
    {
        return DateTime.Parse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
    }
}

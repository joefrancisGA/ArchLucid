using System.Globalization;

using ArchLucid.Contracts.User;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests;

[Trait("Category", "Unit")]
public sealed class WorkingWorkspaceContinuityValuesTests
{
    [Fact]
    public void Serialize_round_trips_pins_and_recents()
    {
        WorkingWorkspaceContinuityDto continuity = new()
        {
            FavoriteReviews =
            [
                new FavoriteReviewEntryDto
                {
                    RunId = "run-1",
                    Title = "Payments",
                    PinnedAtUtc = "2026-09-13T12:00:00Z",
                    ArchitectureId = "arch-1",
                },
            ],
            RecentViewEntries =
            [
                new OperatorRecentViewEntryDto
                {
                    Href = "/architecture/architectures/arch-1",
                    Label = "Architecture",
                    Kind = "architecture",
                    VisitedAtUtc = "2026-09-13T12:01:00Z",
                    ArchitectureId = "arch-1",
                },
            ],
            UpdatedAtUtc = "2026-09-13T12:02:00Z",
        };

        string json = WorkingWorkspaceContinuityValues.Serialize(continuity);
        WorkingWorkspaceContinuityDto? parsed = WorkingWorkspaceContinuityValues.TryParse(json);

        parsed.Should().NotBeNull();
        parsed!.FavoriteReviews.Should().HaveCount(1);
        parsed.FavoriteReviews[0].RunId.Should().Be("run-1");
        parsed.FavoriteReviews[0].ArchitectureId.Should().Be("arch-1");
        parsed.RecentViewEntries.Should().HaveCount(1);
        parsed.RecentViewEntries[0].ArchitectureId.Should().Be("arch-1");
        parsed.UpdatedAtUtc.Should().Be("2026-09-13T12:02:00Z");
    }

    [Fact]
    public void TryParse_rejects_invalid_json()
    {
        WorkingWorkspaceContinuityValues.TryParse("{not-json").Should().BeNull();
    }

    [Fact]
    public void Serialize_keeps_normalized_pin_and_recent_timestamps_across_host_cultures()
    {
        CultureInfo original = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
            WorkingWorkspaceContinuityDto continuity = BuildMaxNormalizedContinuity();
            continuity.FavoriteReviews[0].PinnedAtUtc = "31/12/2026 13:15:00";
            continuity.RecentViewEntries[0].VisitedAtUtc = "31/12/2026 13:15:00";
            continuity.UpdatedAtUtc = "2026-12-31T14:20:00+01:00";
            string json = WorkingWorkspaceContinuityValues.Serialize(continuity);

            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
            WorkingWorkspaceContinuityDto parsed = WorkingWorkspaceContinuityValues.NormalizeOrDefault(json);

            parsed.FavoriteReviews.Should().Contain(x => x.PinnedAtUtc == "2026-12-31T13:15:00Z");
            parsed.RecentViewEntries.Should().Contain(x => x.VisitedAtUtc == "2026-12-31T13:15:00Z");
            parsed.UpdatedAtUtc.Should().Be("2026-12-31T13:20:00Z");
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }

    [Fact]
    public void Default_continuity_changes_do_not_leak_between_requests_responses_and_fallbacks()
    {
        SetWorkingWorkspaceContinuityRequest request = new();
        List<FavoriteReviewEntryDto> originalFavorites = request.Continuity.FavoriteReviews;
        List<OperatorRecentViewEntryDto> originalRecents = request.Continuity.RecentViewEntries;
        string? originalWatermark = request.Continuity.UpdatedAtUtc;

        try
        {
            request.Continuity.FavoriteReviews = [.. originalFavorites, new() { RunId = "run-1" }];
            request.Continuity.RecentViewEntries = [.. originalRecents, new() { Href = "/architecture/reviews" }];
            request.Continuity.UpdatedAtUtc = "2026-09-13T12:02:00Z";

            WorkingWorkspaceContinuityDto[] otherDefaults =
            [
                new SetWorkingWorkspaceContinuityRequest().Continuity,
                new UserPreferencesResponse().WorkingWorkspaceContinuity,
                WorkingWorkspaceContinuityValues.NormalizeOrDefault(null),
                WorkingWorkspaceContinuityValues.NormalizeOrDefault("{invalid"),
            ];

            foreach (WorkingWorkspaceContinuityDto other in otherDefaults)
            {
                other.Should().NotBeSameAs(request.Continuity);
                other.FavoriteReviews.Should().BeEmpty();
                other.RecentViewEntries.Should().BeEmpty();
                other.UpdatedAtUtc.Should().BeNull();
            }
        }
        finally
        {
            request.Continuity.FavoriteReviews = originalFavorites;
            request.Continuity.RecentViewEntries = originalRecents;
            request.Continuity.UpdatedAtUtc = originalWatermark;
        }
    }

    [Fact]
    public void NormalizeOrDefault_returns_default_when_unset()
    {
        WorkingWorkspaceContinuityDto continuity = WorkingWorkspaceContinuityValues.NormalizeOrDefault(null);

        continuity.FavoriteReviews.Should().BeEmpty();
        continuity.RecentViewEntries.Should().BeEmpty();
        continuity.UpdatedAtUtc.Should().BeNull();
    }

    [Fact]
    public void Serialize_max_normalized_payload_exceeds_legacy_user_settings_column_width()
    {
        WorkingWorkspaceContinuityDto continuity = BuildMaxNormalizedContinuity();

        string json = WorkingWorkspaceContinuityValues.Serialize(continuity);

        json.Length.Should().BeGreaterThan(512, "IH-066 payloads exceed dbo.UserSettings.PreferenceValue NVARCHAR(512)");
        json.Length.Should().BeLessThan(8000, "normalized continuity should stay within a single NVARCHAR(MAX) row");
    }

    private static WorkingWorkspaceContinuityDto BuildMaxNormalizedContinuity()
    {
        List<FavoriteReviewEntryDto> favoriteReviews = [];
        List<OperatorRecentViewEntryDto> recentViewEntries = [];

        for (int index = 0; index < 20; index++)
        {
            favoriteReviews.Add(
                new FavoriteReviewEntryDto
                {
                    RunId = $"{index:D8}-2d21-468c-b142-f184b9c78d14",
                    Title = $"Architecture review package {index}",
                    PinnedAtUtc = "2026-09-13T12:00:00.000Z",
                });
        }

        for (int index = 0; index < 8; index++)
        {
            string architectureId = $"{index:D8}-9fba-408a-b9ce-2794678c4281";

            recentViewEntries.Add(
                new OperatorRecentViewEntryDto
                {
                    Href = $"/architecture/architectures/{architectureId}",
                    Label = $"Architecture workspace {index}",
                    Kind = "architecture",
                    VisitedAtUtc = "2026-09-13T12:01:00.000Z",
                    ArchitectureId = architectureId,
                    ParentArchitectureId = $"{index:D8}-408a-b9ce-2794-678c4281abcd",
                });
        }

        return new WorkingWorkspaceContinuityDto
        {
            FavoriteReviews = favoriteReviews,
            RecentViewEntries = recentViewEntries,
            UpdatedAtUtc = "2026-09-13T12:02:00.000Z",
        };
    }
}

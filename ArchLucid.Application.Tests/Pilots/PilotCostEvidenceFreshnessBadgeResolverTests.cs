using ArchLucid.Application.Pilots;
using ArchLucid.Contracts.Roi;

namespace ArchLucid.Application.Tests.Pilots;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class PilotCostEvidenceFreshnessBadgeResolverTests
{
    private static readonly DateTime EvaluationUtc = new(2026, 11, 29, 12, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData(-91, RoiCostEvidenceFreshness.Stale)]
    [InlineData(-90, RoiCostEvidenceFreshness.Fresh)]
    [InlineData(0, RoiCostEvidenceFreshness.Fresh)]
    [InlineData(1, RoiCostEvidenceFreshness.Missing)]
    public void Resolve_uses_utc_contract_and_exact_stale_boundary(int collectionDaysFromNow, string expected)
    {
        DateTime utcTimestamp = EvaluationUtc.AddDays(collectionDaysFromNow);
        DateTime offsetFree = DateTime.SpecifyKind(utcTimestamp, DateTimeKind.Unspecified);

        Assert.Equal(expected, PilotCostEvidenceFreshnessBadgeResolver.Resolve(utcTimestamp, false, EvaluationUtc, 90));
        Assert.Equal(expected, PilotCostEvidenceFreshnessBadgeResolver.Resolve(offsetFree, false, EvaluationUtc, 90));
    }

    [Fact]
    public void Resolve_treats_offset_free_collection_time_as_utc_at_the_stale_boundary()
    {
        DateTime offsetFree = DateTime.SpecifyKind(EvaluationUtc.AddDays(-90).AddTicks(-1), DateTimeKind.Unspecified);

        Assert.Equal(RoiCostEvidenceFreshness.Stale,
            PilotCostEvidenceFreshnessBadgeResolver.Resolve(offsetFree, false, EvaluationUtc, 90));
    }

    [Fact]
    public void Resolve_does_not_badge_missing_or_demo_data()
    {
        Assert.Equal(RoiCostEvidenceFreshness.Missing,
            PilotCostEvidenceFreshnessBadgeResolver.Resolve(null, false, EvaluationUtc, 90));
        Assert.Equal(RoiCostEvidenceFreshness.Missing,
            PilotCostEvidenceFreshnessBadgeResolver.Resolve(EvaluationUtc.AddDays(-1), true, EvaluationUtc, 90));
    }

    [Fact]
    public void Resolve_keeps_the_configured_threshold_and_the_90_day_default()
    {
        DateTime timestamp = EvaluationUtc.AddDays(-30);

        Assert.Equal(RoiCostEvidenceFreshness.Stale,
            PilotCostEvidenceFreshnessBadgeResolver.Resolve(timestamp, false, EvaluationUtc, 29));
        Assert.Equal(RoiCostEvidenceFreshness.Fresh,
            PilotCostEvidenceFreshnessBadgeResolver.Resolve(timestamp, false, EvaluationUtc, 0));
    }
}

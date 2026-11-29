using ArchLucid.Application.Findings;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Findings;

[Trait("Category", "Unit")]
public sealed class InventoryCollectionFreshnessGateTests
{
    [Fact]
    public void ShouldSuppressInventoryFindings_returns_true_when_collection_missing()
    {
        InventoryCollectionFreshnessGate
            .ShouldSuppressInventoryFindings(null, DateTime.UtcNow, 90)
            .Should()
            .BeTrue();
    }

    [Fact]
    public void ShouldSuppressInventoryFindings_returns_true_when_collection_stale()
    {
        DateTime now = new(2026, 8, 13, 0, 0, 0, DateTimeKind.Utc);
        DateTime collected = now.AddDays(-91);

        InventoryCollectionFreshnessGate
            .ShouldSuppressInventoryFindings(collected, now, 90)
            .Should()
            .BeTrue();
    }

    [Fact]
    public void ShouldSuppressInventoryFindings_returns_false_when_collection_fresh()
    {
        DateTime now = new(2026, 8, 13, 0, 0, 0, DateTimeKind.Utc);
        DateTime collected = now.AddDays(-10);

        InventoryCollectionFreshnessGate
            .ShouldSuppressInventoryFindings(collected, now, 90)
            .Should()
            .BeFalse();
    }
    [Theory]
    [InlineData(-1, true)]
    [InlineData(0, false)]
    [InlineData(1, false)]
    public void ShouldSuppressInventoryFindings_preserves_unzoned_utc_ticks_at_cutoff(
        int hoursFromCutoff,
        bool expectedSuppressed)
    {
        DateTime now = new(2026, 11, 29, 12, 0, 0, DateTimeKind.Utc);
        DateTime utcCollection = now.AddDays(-90).AddHours(hoursFromCutoff);
        DateTime unzonedCollection = DateTime.SpecifyKind(utcCollection, DateTimeKind.Unspecified);

        Assert.Equal(expectedSuppressed,
            InventoryCollectionFreshnessGate.ShouldSuppressInventoryFindings(utcCollection, now, 90));
        Assert.Equal(expectedSuppressed,
            InventoryCollectionFreshnessGate.ShouldSuppressInventoryFindings(unzonedCollection, now, 90));
        Assert.Equal(expectedSuppressed,
            InventoryCollectionFreshnessGate.ShouldSuppressInventoryFindings(utcCollection.ToLocalTime(), now, 90));
    }
}

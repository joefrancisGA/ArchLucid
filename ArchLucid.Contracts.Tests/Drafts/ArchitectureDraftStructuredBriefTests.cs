using ArchLucid.Contracts.Drafts;

using FluentAssertions;

using Xunit;

namespace ArchLucid.Contracts.Tests.Drafts;

[Trait("Category", "Unit")]
public sealed class ArchitectureDraftStructuredBriefTests
{
    [Theory]
    [InlineData("Skipped — not a stored constraint.")]
    [InlineData(" skipped - not a stored constraint. ")]
    [InlineData("SKIPPED – NOT A STORED CONSTRAINT.")]
    public void Current_skipped_label_is_an_unknown_marker_not_a_confirmed_fact(string marker)
    {
        ArchitectureDraftStructuredBrief.IsUnknownConfirmSentinel(marker).Should().BeTrue();
        ArchitectureDraftStructuredBrief.IsConfirmedBriefEntry(marker).Should().BeFalse();
        ArchitectureDraftStructuredBrief.QualityAttributeMeetsMinimum(marker).Should().BeFalse();
    }

    [Fact]
    public void QualityAttributeMeetsMinimum_accepts_qualitative_chip()
    {
        ArchitectureDraftStructuredBrief.QualityAttributeMeetsMinimum("defense in depth")
            .Should().BeTrue();
    }

    [Fact]
    public void QualityAttributeMeetsMinimum_rejects_unknown_sentinel_only()
    {
        ArchitectureDraftStructuredBrief.QualityAttributeMeetsMinimum(
                ArchitectureDraftStructuredBrief.UnknownConfirmBeforeReview)
            .Should().BeFalse();
    }

    [Fact]
    public void IsUnknownConfirmSentinel_treats_case_variants_as_unknown()
    {
        ArchitectureDraftStructuredBrief.IsUnknownConfirmSentinel("unknown — confirm before review")
            .Should().BeTrue();
    }

    [Fact]
    public void QualityAttributeMeetsMinimum_rejects_case_variant_unknown_sentinel()
    {
        ArchitectureDraftStructuredBrief.QualityAttributeMeetsMinimum("unknown — confirm before review")
            .Should().BeFalse();
    }

    [Theory]
    [InlineData("Unknown - confirm before review")]
    [InlineData("unknown – confirm before review")]
    public void IsUnknownConfirmSentinel_treats_dash_variants_as_unknown(string variant)
    {
        ArchitectureDraftStructuredBrief.IsUnknownConfirmSentinel(variant)
            .Should().BeTrue();
    }

    [Theory]
    [InlineData("Unknown - confirm before review")]
    [InlineData("unknown – confirm before review")]
    public void QualityAttributeMeetsMinimum_rejects_dash_variant_unknown_sentinel(string variant)
    {
        ArchitectureDraftStructuredBrief.QualityAttributeMeetsMinimum(variant)
            .Should().BeFalse();
    }

    [Fact]
    public void QualityAttributeMeetsMinimum_rejects_comma_delimited_unknown_sentinel_chip()
    {
        ArchitectureDraftStructuredBrief.QualityAttributeMeetsMinimum(
                "defense in depth, Unknown - confirm before review")
            .Should().BeFalse("comma-delimited unknown sentinel chips must not satisfy the minimum");
    }
}

using ArchLucid.Application.Analysis.HistoricalRevalidation;
using ArchLucid.Core.Analysis.HistoricalRevalidation;
using ArchLucid.Core.Scoping;

using Xunit;

namespace ArchLucid.Application.Tests.Analysis.HistoricalRevalidation;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class HistoricalCorrectionNoticePreviewTests
{
    private static readonly ProjectScopeKey Scope =
        ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

    [Fact]
    public void Preview_blocks_notice_required_when_human_adjudication_is_pending()
    {
        Assert.Equal(
            HistoricalCorrectionNoticePreview.ReviewRequired,
            HistoricalCorrectionNoticePreview.Preview(
                HistoricalCorrectionMateriality.VerifiedMaterial,
                HistoricalCorrectionNoticeObligation.RecordedRequired,
                scopeVerified: true,
                humanAdjudicationPending: true));
    }

    [Theory]
    [InlineData(HistoricalCorrectionMateriality.VerifiedMaterial, HistoricalCorrectionNoticeObligation.RecordedNone, true,
        HistoricalCorrectionNoticePreview.NoticeRequired)]
    [InlineData(HistoricalCorrectionMateriality.VerifiedNoChange, HistoricalCorrectionNoticeObligation.RecordedNone, true,
        HistoricalCorrectionNoticePreview.LogOnly)]
    [InlineData(HistoricalCorrectionMateriality.VerifiedNoChange, HistoricalCorrectionNoticeObligation.RecordedRequired, true,
        HistoricalCorrectionNoticePreview.NoticeRequired)]
    [InlineData(HistoricalCorrectionMateriality.VerifiedNoChange, HistoricalCorrectionNoticeObligation.Unresolved, true,
        HistoricalCorrectionNoticePreview.ReviewRequired)]
    [InlineData(HistoricalCorrectionMateriality.Inconclusive, HistoricalCorrectionNoticeObligation.RecordedNone, true,
        HistoricalCorrectionNoticePreview.ReviewRequired)]
    [InlineData(HistoricalCorrectionMateriality.VerifiedMaterial, HistoricalCorrectionNoticeObligation.RecordedNone, false,
        HistoricalCorrectionNoticePreview.ReviewRequired)]
    public void Preview_matches_offline_notice_triage(
        HistoricalCorrectionMateriality materiality,
        HistoricalCorrectionNoticeObligation obligation,
        bool scopeVerified,
        string expected)
    {
        Assert.Equal(expected, HistoricalCorrectionNoticePreview.Preview(materiality, obligation, scopeVerified));
    }

    [Fact]
    public void PreviewDistinct_collapses_identical_inputs_and_flags_conflicts()
    {
        HistoricalCorrectionNoticePreview.ReviewedCorrection first = new(
            Scope, "corr-1", HistoricalCorrectionMateriality.VerifiedMaterial,
            HistoricalCorrectionNoticeObligation.RecordedNone, true);
        HistoricalCorrectionNoticePreview.ReviewedCorrection conflict = new(
            Scope, "corr-1", HistoricalCorrectionMateriality.VerifiedNoChange,
            HistoricalCorrectionNoticeObligation.RecordedNone, true);
        IReadOnlyDictionary<string, string> distinct = HistoricalCorrectionNoticePreview.PreviewDistinct([first, conflict]);
        Assert.Equal(HistoricalCorrectionNoticePreview.ReviewRequired, distinct.Values.Single());
    }

    [Fact]
    public void PreviewDistinct_requires_verified_scope()
    {
        HistoricalCorrectionNoticePreview.ReviewedCorrection invalid = new(
            Scope, "corr-1", HistoricalCorrectionMateriality.VerifiedMaterial,
            HistoricalCorrectionNoticeObligation.RecordedNone, false);
        Assert.Throws<ArgumentException>(() => HistoricalCorrectionNoticePreview.PreviewDistinct([invalid]));
    }

    [Fact]
    public void PreviewDistinct_blocks_notice_required_when_human_adjudication_is_pending()
    {
        HistoricalCorrectionNoticePreview.ReviewedCorrection pending = new(
            Scope,
            "corr-1",
            HistoricalCorrectionMateriality.VerifiedMaterial,
            HistoricalCorrectionNoticeObligation.RecordedNone,
            ScopeVerified: true,
            HumanAdjudicationPending: true);

        IReadOnlyDictionary<string, string> distinct = HistoricalCorrectionNoticePreview.PreviewDistinct([pending]);

        Assert.Equal(HistoricalCorrectionNoticePreview.ReviewRequired, distinct.Values.Single());
    }

    [Theory]
    [InlineData(true, HistoricalCorrectionNoticePreview.ReviewRequired)]
    [InlineData(false, HistoricalCorrectionNoticePreview.NoticeRequired)]
    public void Preview_blocks_notice_required_while_human_adjudication_is_pending(
        bool humanAdjudicationPending,
        string expected)
    {
        Assert.Equal(
            expected,
            HistoricalCorrectionNoticePreview.Preview(
                HistoricalCorrectionMateriality.VerifiedMaterial,
                HistoricalCorrectionNoticeObligation.RecordedNone,
                scopeVerified: true,
                humanAdjudicationPending));
    }
}
using ArchLucid.Application.Runs.Finalization;

namespace ArchLucid.Application.Tests.Runs.Finalization;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class FinalizeQualityScorecardWordingTests
{
    [Theory]
    [InlineData(1, "1 unresolved blocking finding still needs disposition.")]
    [InlineData(2, "2 unresolved blocking findings still need disposition.")]
    public void Blocking_findings_agree_with_count(int count, string expected) =>
        Assert.Equal(expected, FinalizeQualityScorecardBlockedReasonFormatter.BlockingFindings(count));

    [Theory]
    [InlineData(1, "1 mandatory requirement lacks a design decision.")]
    [InlineData(2, "2 mandatory requirements lack a design decision.")]
    public void Requirements_agree_with_count(int count, string expected) =>
        Assert.Equal(expected, FinalizeQualityScorecardBlockedReasonFormatter.UncoveredMandatoryRequirements(count));

    [Theory]
    [InlineData(1, "1 critical model field was extracted with low confidence — caveat or re-ingest before sponsor export.")]
    [InlineData(2, "2 critical model fields were extracted with low confidence — caveat or re-ingest before sponsor export.")]
    public void Extraction_confidence_agrees_with_count(int count, string expected) =>
        Assert.Equal(expected, FinalizeQualityScorecardBlockedReasonFormatter.LowExtractionConfidence(count));

    [Fact]
    public void Other_single_item_reasons_use_singular_verbs()
    {
        Assert.Equal("1 existential assumption still needs confirmation before finalize.",
            FinalizeQualityScorecardBlockedReasonFormatter.ExistentialAssumptions(1));
        Assert.Equal("1 open question still needs answers before the package is defensible.",
            FinalizeQualityScorecardBlockedReasonFormatter.OpenCannotDetermine(1));
        Assert.Equal("1 hypothesis finding still needs evidence before treating it as publishable fact.",
            FinalizeQualityScorecardBlockedReasonFormatter.OpenVerifyHypotheses(1));
        Assert.Equal("1 deferred finding still needs revisit before finalize.",
            FinalizeQualityScorecardBlockedReasonFormatter.OpenDeferred(1));
        Assert.Equal("1 contradiction finding still needs reconciliation before finalize.",
            FinalizeQualityScorecardBlockedReasonFormatter.OpenContradictions(1));
        Assert.Equal("1 unverified assumption remains — confirm or caveat existential ones before finalize.",
            FinalizeQualityScorecardBlockedReasonFormatter.UnverifiedAssumptions(1));
        Assert.Equal("1 high-severity finding still needs an accepted-risk disposition or decision-register row before finalize.",
            FinalizeQualityScorecardBlockedReasonFormatter.UnresolvedHighSeverityDispositions(1));
    }
}

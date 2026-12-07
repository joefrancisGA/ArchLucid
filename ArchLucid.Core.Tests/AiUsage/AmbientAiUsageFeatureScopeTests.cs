using ArchLucid.Core.AiUsage;

namespace ArchLucid.Core.Tests.AiUsage;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class AmbientAiUsageFeatureScopeTests
{
    [Fact]
    public void Current_WhenScopeNotPushed_ReturnsUnspecified_NotReviewAnalysis()
    {
        Assert.Equal(AiUsageFeature.Unspecified, AmbientAiUsageFeatureScope.Current);
        Assert.NotEqual(AiUsageFeature.ReviewAnalysis, AmbientAiUsageFeatureScope.Current);
    }

    [Fact]
    public void Push_SetsCurrentUntilDisposed()
    {
        Assert.Equal(AiUsageFeature.Unspecified, AmbientAiUsageFeatureScope.Current);

        using (AmbientAiUsageFeatureScope.Push(AiUsageFeature.EvidenceQa))
        {
            Assert.Equal(AiUsageFeature.EvidenceQa, AmbientAiUsageFeatureScope.Current);
        }

        Assert.Equal(AiUsageFeature.Unspecified, AmbientAiUsageFeatureScope.Current);
    }

    [Fact]
    public void Push_NestedScopes_RestorePriorOnDispose()
    {
        using (AmbientAiUsageFeatureScope.Push(AiUsageFeature.QuickScan))
        {
            using (AmbientAiUsageFeatureScope.Push(AiUsageFeature.ReportGeneration))
            {
                Assert.Equal(AiUsageFeature.ReportGeneration, AmbientAiUsageFeatureScope.Current);
            }

            Assert.Equal(AiUsageFeature.QuickScan, AmbientAiUsageFeatureScope.Current);
        }

        Assert.Equal(AiUsageFeature.Unspecified, AmbientAiUsageFeatureScope.Current);
    }
}
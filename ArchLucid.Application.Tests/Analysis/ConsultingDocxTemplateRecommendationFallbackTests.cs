using ArchLucid.Application.Analysis;

namespace ArchLucid.Application.Tests.Analysis;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class ConsultingDocxTemplateRecommendationFallbackTests
{
    [Fact]
    public void Missing_preferred_template_explains_the_actual_fallback()
    {
        ConsultingDocxTemplateRecommendationService service = new(new LimitedCatalog());

        ConsultingDocxProfileRecommendation recommendation = service.Recommend(
            new ConsultingDocxProfileRecommendationRequest { RegulatedEnvironment = true });

        Assert.Equal("custom", recommendation.RecommendedProfileName);
        Assert.Equal("Custom Report", recommendation.RecommendedProfileDisplayName);
        Assert.Contains("regulated", recommendation.Reason, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("not registered", recommendation.Reason, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Custom Report", recommendation.Reason, StringComparison.Ordinal);
        Assert.Equal("internal", Assert.Single(recommendation.AlternativeProfiles));
    }

    [Fact]
    public void Available_preferred_template_retains_contextual_reason()
    {
        ConsultingDocxTemplateRecommendationService service = new(new DefaultConsultingDocxTemplateProfileResolver());

        ConsultingDocxProfileRecommendation recommendation = service.Recommend(
            new ConsultingDocxProfileRecommendationRequest
            {
                RegulatedEnvironment = true,
                ExecutiveFriendly = true,
            });

        Assert.Equal(ConsultingDocxProfiles.Regulated, recommendation.RecommendedProfileName);
        Assert.Contains("control-heavy", recommendation.Reason, StringComparison.Ordinal);
        Assert.DoesNotContain("not registered", recommendation.Reason, StringComparison.OrdinalIgnoreCase);
    }

    private sealed class LimitedCatalog : IConsultingDocxTemplateProfileResolver
    {
        public ConsultingDocxTemplateProfileCatalog GetCatalog() => new()
        {
            Profiles =
            [
                new() { ProfileName = "custom", ProfileDisplayName = "Custom Report", DisplayOrder = 20 },
                new() { ProfileName = "internal", ProfileDisplayName = "Internal Report", DisplayOrder = 10 },
            ],
        };
    }
}

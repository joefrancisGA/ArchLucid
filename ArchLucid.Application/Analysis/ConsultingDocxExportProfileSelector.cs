namespace ArchLucid.Application.Analysis;

/// <summary>
///     Default implementation of <see cref = "IConsultingDocxExportProfileSelector"/>.
/// </summary>
/// <remarks>
///     When an explicit profile name is given it is passed through directly after a
///     catalog look-up to enrich the display name. When no profile is given,
///     <see cref = "IConsultingDocxTemplateRecommendationService.Recommend"/> is called
///     to infer the best profile from context signals.
/// </remarks>
public sealed class ConsultingDocxExportProfileSelector(
    IConsultingDocxTemplateProfileResolver profileResolver,
    IConsultingDocxTemplateRecommendationService recommendationService) : IConsultingDocxExportProfileSelector
{
    private readonly IConsultingDocxTemplateRecommendationService _recommendationService =
        recommendationService ?? throw new ArgumentNullException(nameof(recommendationService));

    private readonly IConsultingDocxTemplateProfileResolver _profileResolver = profileResolver ?? throw new ArgumentNullException(nameof(profileResolver));

    /// <inheritdoc/>
    public ResolvedConsultingDocxExportProfile Resolve(string? templateProfile, ConsultingDocxProfileRecommendationRequest recommendationRequest)
    {
        ArgumentNullException.ThrowIfNull(recommendationRequest);
        if (!string.IsNullOrWhiteSpace(templateProfile))
        {
            string requestedProfile = templateProfile.Trim();
            ConsultingDocxTemplateProfileCatalog catalog = _profileResolver.GetCatalog();
            ConsultingDocxTemplateProfileInfo? summary =
                catalog.Profiles.FirstOrDefault(x => string.Equals(x.ProfileName, requestedProfile, StringComparison.OrdinalIgnoreCase));
            return new ResolvedConsultingDocxExportProfile
            {
                SelectedProfileName = summary?.ProfileName ?? requestedProfile,
                SelectedProfileDisplayName = summary?.ProfileDisplayName ?? requestedProfile,
                WasAutoSelected = false,
                ResolutionReason = "Template profile was explicitly specified by the caller."
            };
        }

        ConsultingDocxProfileRecommendation recommendation = recommendationService.Recommend(recommendationRequest);
        return new ResolvedConsultingDocxExportProfile
        {
            SelectedProfileName = recommendation.RecommendedProfileName,
            SelectedProfileDisplayName = recommendation.RecommendedProfileDisplayName,
            WasAutoSelected = true,
            ResolutionReason = recommendation.Reason
        };
    }
}

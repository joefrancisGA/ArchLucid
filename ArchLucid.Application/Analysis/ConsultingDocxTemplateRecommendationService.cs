namespace ArchLucid.Application.Analysis;

/// <summary>
///     Selects the most appropriate consulting Docx template profile based on delivery
///     context signals present in a <see cref = "ConsultingDocxProfileRecommendationRequest"/>.
/// </summary>
/// <remarks>
///     Profile resolution follows a priority order: regulated &gt; sponsor &gt; external delivery &gt;
///     technical depth &gt; audience keyword inference &gt; safe default. The default is
///     <see cref = "ConsultingDocxProfiles.Client"/> when no strong signal is detected.
/// </remarks>
public sealed class ConsultingDocxTemplateRecommendationService(IConsultingDocxTemplateProfileResolver profileResolver)
    : IConsultingDocxTemplateRecommendationService
{
    private readonly IConsultingDocxTemplateProfileResolver _profileResolver = profileResolver ?? throw new ArgumentNullException(nameof(profileResolver));

    /// <inheritdoc/>
    public ConsultingDocxProfileRecommendation Recommend(ConsultingDocxProfileRecommendationRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ConsultingDocxTemplateProfileCatalog catalog = _profileResolver.GetCatalog();
        if (catalog.Profiles.Count == 0)
            throw new InvalidOperationException("No consulting Docx template profiles are registered. " +
                                                "Ensure the profile resolver returns at least one profile.");
        string preferredProfile;
        string reason;
        if (request.RegulatedEnvironment)
        {
            preferredProfile = ConsultingDocxProfiles.Regulated;
            reason = "A regulated review was indicated, so a control-heavy report with stronger governance and appendix coverage is the best fit.";
        }
        else if (request.ExecutiveFriendly)
        {
            preferredProfile = ConsultingDocxProfiles.Sponsor;
            reason = "An sponsor-friendly output was requested, so a shorter stakeholder-oriented brief is the best fit.";
        }
        else if (request.ExternalDelivery)
        {
            preferredProfile = ConsultingDocxProfiles.Client;
            reason = "External delivery was indicated, so the balanced client-facing report is the best fit.";
        }
        else if (request.NeedDetailedEvidence || request.NeedExecutionTraces || request.NeedDeterminismOrCompareAppendices)
        {
            preferredProfile = ConsultingDocxProfiles.Internal;
            reason = "Detailed evidence, traceability, or replay/comparison depth was requested, so the internal technical review profile is the best fit.";
        }
        else if (!string.IsNullOrWhiteSpace(request.Audience) && request.Audience.Contains("sponsor", StringComparison.OrdinalIgnoreCase))
        {
            preferredProfile = ConsultingDocxProfiles.Sponsor;
            reason = "The audience indicates executives or sponsors, so the sponsor brief is the best fit.";
        }
        else if (!string.IsNullOrWhiteSpace(request.Audience) && (request.Audience.Contains("audit", StringComparison.OrdinalIgnoreCase) ||
                                                                  request.Audience.Contains("compliance", StringComparison.OrdinalIgnoreCase) ||
                                                                  request.Audience.Contains("regulator", StringComparison.OrdinalIgnoreCase)))
        {
            preferredProfile = ConsultingDocxProfiles.Regulated;
            reason = "The audience indicates compliance, audit, or regulated review, so the regulated profile is the best fit.";
        }
        else if (!string.IsNullOrWhiteSpace(request.Audience) && (request.Audience.Contains("client", StringComparison.OrdinalIgnoreCase) ||
                                                                  request.Audience.Contains("external", StringComparison.OrdinalIgnoreCase)))
        {
            preferredProfile = ConsultingDocxProfiles.Client;
            reason = "The audience indicates an external or client-facing reader, so the client delivery profile is the best fit.";
        }
        else
        {
            preferredProfile = ConsultingDocxProfiles.Client;
            reason = "No strong specialized signal was provided, so the balanced client delivery profile is the safest default.";
        }

        ConsultingDocxTemplateProfileInfo? selected = catalog.Profiles.FirstOrDefault(
            x => string.Equals(x.ProfileName, preferredProfile, StringComparison.OrdinalIgnoreCase));

        if (selected is null)
        {
            selected = catalog.Profiles[0];
            string selectedLabel = string.IsNullOrWhiteSpace(selected.ProfileDisplayName)
                ? selected.ProfileName
                : selected.ProfileDisplayName;
            reason = $"The preferred template '{preferredProfile}' is not registered. The first available template, '{selectedLabel}', was selected instead.";
        }

        List<string> alternatives = catalog.Profiles.Where(
                x => !string.Equals(x.ProfileName, selected.ProfileName, StringComparison.OrdinalIgnoreCase))
            .OrderBy(x => x.DisplayOrder).Select(x => x.ProfileName).Take(3).ToList();
        return new ConsultingDocxProfileRecommendation
        {
            RecommendedProfileName = selected.ProfileName,
            RecommendedProfileDisplayName = selected.ProfileDisplayName,
            Reason = reason,
            AlternativeProfiles = alternatives
        };
    }
}

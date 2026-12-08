using Microsoft.Extensions.Logging;

namespace ArchLucid.Application.Governance;

/// <summary>Read-only FND-137 → FND-138/139 bridge until validity producers and delivery exist.</summary>
internal static class ConditionalRiskAcceptanceRevalidationPostSelectionHandoff
{
    internal static void LogDeferredValidityAndNoticePreview(
        ILogger logger,
        IReadOnlyList<Guid> selectedRiskExceptionIds)
    {
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(selectedRiskExceptionIds);

        if (selectedRiskExceptionIds.Count == 0)
            return;

        List<ConditionalRiskAcceptanceReconsiderationPreview.Step> steps = new(selectedRiskExceptionIds.Count);

        foreach (Guid riskExceptionId in selectedRiskExceptionIds)
        {
            steps.Add(new ConditionalRiskAcceptanceReconsiderationPreview.Step(
                riskExceptionId.ToString("D"),
                ConditionalRiskAcceptanceConditionValidity.Outcome.ReviewRequired));
        }

        ConditionalRiskAcceptanceReconsiderationPreview.Preview preview =
            ConditionalRiskAcceptanceReconsiderationPreview.Project(
                steps,
                previouslyOpenReviews: new HashSet<string>(StringComparer.Ordinal));

        logger.LogInformation(
            "FND-137→138/139 handoff (validity deferred): selected={SelectedCount}, openReviews={OpenReviewCount}, noticeIntents={NoticeIntentCount}",
            selectedRiskExceptionIds.Count,
            preview.OpenReviews.Count,
            preview.NoticeIntents.Count);
    }
}
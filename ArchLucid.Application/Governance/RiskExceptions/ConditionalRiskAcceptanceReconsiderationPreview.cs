namespace ArchLucid.Application.Governance;

/// <summary>
/// FND-139 offline preview of reconsideration openings and notice intents.
/// Captures intents only; never sends customer notices or mutates waiver state.
/// </summary>
public static class ConditionalRiskAcceptanceReconsiderationPreview
{
    private static readonly HashSet<ConditionalRiskAcceptanceConditionValidity.Outcome> ReviewStates =
    [
        ConditionalRiskAcceptanceConditionValidity.Outcome.ReviewRequired,
        ConditionalRiskAcceptanceConditionValidity.Outcome.EvidenceInsufficient,
    ];

    public sealed record Step(string AcceptanceId, ConditionalRiskAcceptanceConditionValidity.Outcome State);

    public sealed record Preview(
        IReadOnlyList<string> OpenReviews,
        IReadOnlyList<string> NoticeIntents,
        IReadOnlySet<string> OpenReviewSet);

    public static Preview Project(IReadOnlyList<Step> current, IReadOnlySet<string> previouslyOpenReviews)
    {
        ArgumentNullException.ThrowIfNull(current);
        ArgumentNullException.ThrowIfNull(previouslyOpenReviews);

        HashSet<string> open = new(StringComparer.Ordinal);
        foreach (Step step in current)
        {
            if (ReviewStates.Contains(step.State) && !string.IsNullOrWhiteSpace(step.AcceptanceId))
                open.Add(step.AcceptanceId);
        }

        List<string> notices = open
            .Where(id => !previouslyOpenReviews.Contains(id))
            .OrderBy(id => id, StringComparer.Ordinal)
            .ToList();
        List<string> reviews = open.OrderBy(id => id, StringComparer.Ordinal).ToList();
        return new Preview(reviews, notices, open);
    }
}

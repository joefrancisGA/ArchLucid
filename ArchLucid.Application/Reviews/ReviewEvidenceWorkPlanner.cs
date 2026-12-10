using ArchLucid.Application.Budgeting;

namespace ArchLucid.Application.Reviews;

internal sealed record ReviewEvidenceRead(
    string EvidenceId,
    Guid ProjectId,
    int DecisionRelevance,
    int UncertaintyResolved,
    ReviewWorkUnits Cost,
    string? DecisionQuestion = null,
    bool Required = false);

/// <summary>Rank authorized candidates only. Planning neither reserves work nor reads evidence.</summary>
internal static class ReviewEvidenceWorkPlanner
{
    /// <summary>
    /// Replan after the caller verified that the completed read answered its assigned question.
    /// Only a uniquely described, matching project read can retire equivalent optional reads.
    /// Independently required reads keep their own verification obligations.
    /// </summary>
    internal static IReadOnlyList<ReviewEvidenceRead> RankAfterVerifiedRead(
        Guid projectId, IReadOnlyList<ReviewEvidenceRead> candidates, ReviewWorkUnits remaining,
        string verifiedReadId)
    {
        if (string.IsNullOrWhiteSpace(verifiedReadId))
            return Rank(projectId, candidates, remaining);

        var completed = candidates
            .Where(read => read.ProjectId == projectId && read.EvidenceId == verifiedReadId)
            .Distinct()
            .Take(2)
            .ToArray();
        if (completed is not [var verified])
            return Rank(projectId, candidates, remaining);

        var verifiedDecisionQuestion = verified.DecisionQuestion;
        var verifiedDecisionQuestionIsBlank = string.IsNullOrWhiteSpace(verifiedDecisionQuestion);

        return Rank(
            projectId,
            candidates.Where(read => read.EvidenceId != verifiedReadId
                && (read.Required
                    || verifiedDecisionQuestionIsBlank
                    || !string.Equals(read.DecisionQuestion, verifiedDecisionQuestion, StringComparison.Ordinal))),
            remaining);
    }

    internal static IReadOnlyList<ReviewEvidenceRead> Rank(
        Guid projectId,
        IEnumerable<ReviewEvidenceRead> candidates,
        ReviewWorkUnits budget)
    {
        if (projectId == Guid.Empty || !budget.IsValid)
        {
            throw new ArgumentException("An exact project and non-negative budget are required.");
        }

        return candidates
            .Where(read => read.ProjectId == projectId && !string.IsNullOrWhiteSpace(read.EvidenceId))
            .GroupBy(read => read.EvidenceId, StringComparer.Ordinal)
            // Conflicting descriptions of the same read are not trustworthy.
            .Select(group => group.Distinct().Take(2).ToArray())
            .Where(group => group.Length == 1)
            .Select(group => group[0])
            .Where(read => read.DecisionRelevance > 0 && read.UncertaintyResolved > 0
                && read.Cost.IsValid && read.Cost.Fits(budget))
            .OrderByDescending(read => read.Required)
            .ThenByDescending(read => read.DecisionRelevance)
            .ThenByDescending(read => read.UncertaintyResolved)
            .ThenBy(read => read.Cost.AzureCalls)
            .ThenBy(read => read.Cost.WorkerMilliseconds)
            .ThenBy(read => read.EvidenceId, StringComparer.Ordinal)
            .ToArray();
    }
}

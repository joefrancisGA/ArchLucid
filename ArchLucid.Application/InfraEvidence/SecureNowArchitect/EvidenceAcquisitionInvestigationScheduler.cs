using ArchLucid.Contracts.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

/// <summary>
/// FND-158: value-of-information scheduling over FND-157 candidates. Value/cost ratios are heuristics only;
/// unknown costs fall back to marginal-value ordering without inventing utilities.
/// </summary>
public static class EvidenceAcquisitionInvestigationScheduler
{
    public static IReadOnlyList<EvidenceAcquisitionInvestigationCandidate> PlanExecutionOrder(
        IReadOnlyList<EvidenceAcquisitionInvestigationCandidate> candidates,
        string scopeKey,
        DateTimeOffset utcNow,
        InvestigationResourceBudget remainingBudget,
        IReadOnlySet<string>? completedProbeIds = null)
    {
        ArgumentNullException.ThrowIfNull(candidates);

        if (!remainingBudget.IsValid)
        {
            throw new ArgumentException("Remaining budget must be non-negative.", nameof(remainingBudget));
        }

        IReadOnlyList<EvidenceAcquisitionInvestigationCandidate> eligible =
            EvidenceAcquisitionCandidatePlanner.SelectForScope(candidates, scopeKey, utcNow, completedProbeIds);

        return eligible
            .Where(candidate => FitsBudget(candidate, remainingBudget))
            .OrderByDescending(ValuePerCostHeuristic)
            .ThenByDescending(candidate => EvidenceAcquisitionMarginalValueRanking.SortKey(candidate).tier)
            .ThenByDescending(candidate => EvidenceAcquisitionMarginalValueRanking.SortKey(candidate).score)
            .ThenBy(candidate => candidate.CandidateId, StringComparer.Ordinal)
            .ToList();
    }

    public static IReadOnlyList<EvidenceAcquisitionInvestigationCandidate> ReplanAfterCompletedProbe(
        IReadOnlyList<EvidenceAcquisitionInvestigationCandidate> candidates,
        string scopeKey,
        DateTimeOffset utcNow,
        InvestigationResourceBudget remainingBudget,
        string completedProbeId,
        bool resolvedAssignedQuestion,
        IReadOnlySet<string> completedProbeIds)
    {
        if (string.IsNullOrWhiteSpace(completedProbeId))
        {
            return PlanExecutionOrder(candidates, scopeKey, utcNow, remainingBudget, completedProbeIds);
        }

        EvidenceAcquisitionInvestigationCandidate? completed = candidates.FirstOrDefault(
            candidate => string.Equals(candidate.CandidateId, completedProbeId, StringComparison.Ordinal));

        if (completed is null || !resolvedAssignedQuestion)
        {
            return PlanExecutionOrder(candidates, scopeKey, utcNow, remainingBudget, completedProbeIds);
        }

        string retiredQuestion = completed.EvidenceQuestion;

        IReadOnlyList<EvidenceAcquisitionInvestigationCandidate> remaining = candidates
            .Where(candidate => !string.Equals(candidate.CandidateId, completedProbeId, StringComparison.Ordinal)
                && (candidate.MandatoryCriticalInvestigation
                    || !string.Equals(candidate.EvidenceQuestion, retiredQuestion, StringComparison.Ordinal)
                    || !string.Equals(candidate.HypothesisKey, completed.HypothesisKey, StringComparison.Ordinal)))
            .ToList();

        return PlanExecutionOrder(remaining, scopeKey, utcNow, remainingBudget, completedProbeIds);
    }

    private static bool FitsBudget(EvidenceAcquisitionInvestigationCandidate candidate, InvestigationResourceBudget budget)
    {
        if (candidate.CostEstimateUnavailable)
        {
            return true;
        }

        InvestigationResourceBudget cost = new(candidate.EstimatedAzureApiCalls, candidate.EstimatedWorkerMilliseconds);

        return cost.IsValid && budget.CanAfford(cost);
    }

    private static decimal ValuePerCostHeuristic(EvidenceAcquisitionInvestigationCandidate candidate)
    {
        (int tier, decimal score) = EvidenceAcquisitionMarginalValueRanking.SortKey(candidate);

        if (candidate.CostEstimateUnavailable)
        {
            return tier * 1_000_000m + score;
        }

        decimal cost = 1m + candidate.EstimatedAzureApiCalls + candidate.EstimatedComputeUnits
            + candidate.EstimatedTokenUnits + candidate.EstimatedWorkerMilliseconds;
        if (cost <= 0m)
        {
            return tier * 1_000_000m + score;
        }

        if (tier >= 2)
        {
            return tier * 1_000_000m + (score / cost);
        }

        return score / cost;
    }
}
using ArchLucid.Application.Budgeting;
using ArchLucid.Application.Reviews;
using ArchLucid.Contracts.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

/// <summary>Maps FND-157 candidates into review admission units for FND-158/159 orchestration.</summary>
internal static class EvidenceAcquisitionReviewWorkBridge
{
    public static ReviewEvidenceRead ToReviewEvidenceRead(EvidenceAcquisitionInvestigationCandidate candidate, Guid projectId)
    {
        ArgumentNullException.ThrowIfNull(candidate);

        if (projectId == Guid.Empty || string.IsNullOrWhiteSpace(candidate.CandidateId))
        {
            throw new ArgumentException("Project and candidate identifiers are required.");
        }

        (int tier, decimal score) = EvidenceAcquisitionMarginalValueRanking.SortKey(candidate);
        decimal rawRelevance = ((decimal)tier * 1_000m) + score;
        decimal clampedRelevance = decimal.Max(0m, decimal.Min((decimal)int.MaxValue, rawRelevance));
        int relevance = checked((int)clampedRelevance);
        int uncertainty = Math.Max(candidate.MarginalUnresolvedHighSeverityCount, candidate.OpenAssertionCount);

        if (candidate.CostEstimateUnavailable)
        {
            throw new InvalidOperationException("Cannot create a review work item without a bounded cost estimate.");
        }

        ReviewWorkUnits cost = new(candidate.EstimatedAzureApiCalls, candidate.EstimatedWorkerMilliseconds);

        return new ReviewEvidenceRead(
            candidate.CandidateId,
            projectId,
            relevance,
            Math.Max(uncertainty, 1),
            cost,
            candidate.EvidenceQuestion,
            candidate.MandatoryCriticalInvestigation);
    }

    public static InvestigationResourceBudget ToInvestigationBudget(ReviewWorkUnits units) =>
        new(units.AzureCalls, units.WorkerMilliseconds);
}
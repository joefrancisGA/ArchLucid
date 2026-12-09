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
        int relevance = checked((int)Math.Min(int.MaxValue, tier * 1_000 + score));
        int uncertainty = Math.Max(candidate.MarginalUnresolvedHighSeverityCount, candidate.OpenAssertionCount);

        ReviewWorkUnits cost = candidate.CostEstimateUnavailable
            ? new(0, 0)
            : new(candidate.EstimatedAzureApiCalls, candidate.EstimatedWorkerMilliseconds);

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
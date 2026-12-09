using ArchLucid.Contracts.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

internal static class EvidenceAcquisitionMarginalValueRanking
{
    internal static (int tier, decimal score) SortKey(EvidenceAcquisitionMarginalValue value)
    {
        if (value.Kind == EvidenceAcquisitionValueKind.CalibratedDecisionLossReduction
            && value.CalibratedDecisionLossReduction is decimal calibrated)
        {
            return (2, calibrated);
        }

        return (1, value.OrdinalRank);
    }

    internal static (int tier, decimal score) SortKey(EvidenceAcquisitionInvestigationCandidate candidate) =>
        SortKey(candidate.MarginalValue);
}
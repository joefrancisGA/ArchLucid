namespace ArchLucid.Contracts.InfraEvidence;

/// <summary>
/// Marginal decision value for a read-only evidence probe. Ordinal ranks are explicit bounds when
/// calibrated utilities are unavailable; calibrated values must not be invented from ordinal ranks alone.
/// </summary>
public sealed record EvidenceAcquisitionMarginalValue(
    EvidenceAcquisitionValueKind Kind,
    int OrdinalRank,
    decimal? CalibratedDecisionLossReduction)
{
    public static EvidenceAcquisitionMarginalValue FromOrdinalRank(int ordinalRank) =>
        new(EvidenceAcquisitionValueKind.Ordinal, ordinalRank, null);

    public static EvidenceAcquisitionMarginalValue FromCalibratedLoss(decimal decisionLossReduction) =>
        new(EvidenceAcquisitionValueKind.CalibratedDecisionLossReduction, 0, decisionLossReduction);
}
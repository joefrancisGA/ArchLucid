namespace ArchLucid.Contracts.Findings.DecisionGradeVerification;

/// <summary>
///     A recorded falsification attempt. Survival stays out of the substantiated lane on its own.
/// </summary>
public sealed record AdversarialFalsificationResult(
    string FindingId,
    FalsificationDisposition Disposition,
    string Reason)
{
    public bool EnteredSubstantiatedLane => false;
}

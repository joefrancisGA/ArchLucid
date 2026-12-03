namespace ArchLucid.Contracts.Findings.DecisionGradeVerification;

/// <summary>
///     Who checked one finding. Model self-check is recorded and is never treated as independent.
/// </summary>
public sealed record FindingVerifierRecord(string FindingId, FindingVerifierKind Kind, string BuyerLabel)
{
    public bool IsIndependent =>
        Kind is FindingVerifierKind.IndependentModel
            or FindingVerifierKind.DeterministicRule
            or FindingVerifierKind.InventoryOrIacMatch
            or FindingVerifierKind.HumanApproval;
}

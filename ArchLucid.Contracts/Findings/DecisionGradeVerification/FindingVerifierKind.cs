namespace ArchLucid.Contracts.Findings.DecisionGradeVerification;

/// <summary>
///     What checked a decision-grade finding. Model self-check is never an independent verifier.
/// </summary>
public enum FindingVerifierKind
{
    Unverified = 0,
    ModelSelfCheck = 1,
    IndependentModel = 2,
    DeterministicRule = 3,
    InventoryOrIacMatch = 4,
    HumanApproval = 5,
}

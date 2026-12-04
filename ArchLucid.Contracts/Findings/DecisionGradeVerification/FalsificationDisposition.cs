namespace ArchLucid.Contracts.Findings.DecisionGradeVerification;

/// <summary>
///     Outcome of trying to break a finding. Survival is not the same as substantiation.
/// </summary>
public enum FalsificationDisposition
{
    Refuted = 0,
    Survived = 1,
    NotTestable = 2,
    NeedsHumanInput = 3,
}

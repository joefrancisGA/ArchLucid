using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Findings.DecisionGradeVerification;

namespace ArchLucid.Application.Findings.DecisionGradeVerification;

/// <summary>
///     Fail-closed gate for the stable-conclusion lane. Unresolved high-severity gaps stay unsealed.
/// </summary>
public static class DecisionGradeSealGate
{
    public static DecisionGradeSealDecision Decide(
        Finding finding,
        FindingVerifierRecord verifier,
        FindingEvidenceScopeStatement scope,
        AdversarialFalsificationResult falsification)
    {
        ArgumentNullException.ThrowIfNull(finding);
        ArgumentNullException.ThrowIfNull(verifier);
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(falsification);

        if (finding.Classification is FindingClassification.ChecklistCoverage)
        {
            return new DecisionGradeSealDecision(
                finding.FindingId,
                false,
                "Checklist coverage is outside the decision-grade seal lane.");
        }

        if (!FindingEvidenceScopeResolver.IsHighSeverity(finding))
        {
            return new DecisionGradeSealDecision(
                finding.FindingId,
                true,
                "Severity is below the high-severity seal gate.");
        }

        if (!verifier.IsIndependent)
        {
            return new DecisionGradeSealDecision(
                finding.FindingId,
                false,
                "High-severity finding has no independent verifier.");
        }

        if (scope.UsesUnavailableScope)
        {
            return new DecisionGradeSealDecision(
                finding.FindingId,
                false,
                "High-severity finding has no evidence scope.");
        }

        if (falsification.Disposition is FalsificationDisposition.NotTestable or FalsificationDisposition.NeedsHumanInput)
        {
            return new DecisionGradeSealDecision(
                finding.FindingId,
                false,
                "High-severity falsification is unresolved.");
        }

        if (falsification.Disposition == FalsificationDisposition.Refuted)
        {
            return new DecisionGradeSealDecision(
                finding.FindingId,
                false,
                "Falsification refuted the finding. It stays out of the sealed lane.");
        }

        return new DecisionGradeSealDecision(
            finding.FindingId,
            true,
            "Falsification survived within the tested scope. Survival alone does not substantiate the finding.");
    }
}

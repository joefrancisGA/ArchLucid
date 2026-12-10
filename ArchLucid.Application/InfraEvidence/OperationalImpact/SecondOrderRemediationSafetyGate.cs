using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.InfraEvidence.OperationalImpact;

/// <summary>FND-149 portfolio remediation safety gate composing operational impact, contingency concentration, and equal-benefit rollout preference.</summary>
public static class SecondOrderRemediationSafetyGate
{
    public enum Verdict
    {
        Unknown,
        Eligible,
        Hold,
        Blocked,
    }

    public sealed record EqualBenefitAlternative(
        OperationalScenario Scenario,
        int EqualBenefitScore);

    public sealed record Review(
        Verdict Decision,
        ProjectSnapshotScopeKey Scope,
        OperationalSafetyReview OperationalSafety,
        OperationalConcentrationReview? Concentration,
        EqualBenefitRolloutComparison.Comparison? EqualBenefitPreference,
        CounterfactualOperationalDelta.Review? Counterfactual,
        IReadOnlyList<string> Reasons);

    public static Review Evaluate(
        ProjectSnapshotScopeKey scope,
        OperationalScenario baseline,
        OperationalScenario proposed,
        OperationalSafetyPolicy policy,
        IReadOnlyList<OperationalDependencyContingency> contingencies,
        EqualBenefitAlternative? lowerConcentrationAlternative = null)
    {
        if (scope is null)
        {
            throw new ArgumentNullException(nameof(scope));
        }

        if (baseline is null)
        {
            throw new ArgumentNullException(nameof(baseline));
        }

        if (proposed is null)
        {
            throw new ArgumentNullException(nameof(proposed));
        }

        if (policy is null)
        {
            throw new ArgumentNullException(nameof(policy));
        }

        if (contingencies is null)
        {
            throw new ArgumentNullException(nameof(contingencies));
        }

        List<string> reasons = new List<string>();
        OperationalImpactAssessment proposedAssessment = OperationalImpactEvaluator.Assess(proposed);
        OperationalSafetyReview operationalSafety = OperationalImpactEvaluator.Review(proposedAssessment, policy);

        if (operationalSafety.Decision == OperationalSafety.Unsafe)
        {
            reasons.AddRange(operationalSafety.Reasons);
            reasons.Add("FND-149: operational safety review is Unsafe; remediation blocked.");

            return new Review(Verdict.Blocked, scope, operationalSafety, null, null, null, reasons);
        }

        OperationalScenario concentrationBaseline = NormalizeContingencyBaseline(proposed);
        OperationalConcentrationReview? concentration =
            OperationalDependencyConcentration.Assess(scope, scope, concentrationBaseline, contingencies);

        if (concentration is null)
        {
            reasons.Add("FND-149: contingency concentration review unavailable (scope or graph mismatch).");

            return new Review(Verdict.Unknown, scope, operationalSafety, null, null, null, reasons);
        }

        if (!concentration.CompleteTopology)
        {
            reasons.Add("FND-149: topology incomplete for contingency concentration; hold for evidence.");

            return new Review(
                Verdict.Hold,
                scope,
                operationalSafety,
                concentration,
                null,
                null,
                reasons);
        }

        bool anyDefiniteNewCritical = concentration.Cases.Any(static c => c.DefiniteNewCriticalOutages.Count > 0);

        if (anyDefiniteNewCritical)
        {
            reasons.Add("FND-149: contingency case introduces definite new critical outages.");

            return new Review(
                Verdict.Blocked,
                scope,
                operationalSafety,
                concentration,
                null,
                null,
                reasons);
        }

        CounterfactualOperationalDelta.Review counterfactual =
            CounterfactualOperationalDelta.Compare(baseline, proposed, policy);

        if (counterfactual.IntroducedUnsafeDecision)
        {
            reasons.Add("FND-149: proposed state introduces Unsafe operational decision versus baseline.");

            return new Review(
                Verdict.Blocked,
                scope,
                operationalSafety,
                concentration,
                null,
                counterfactual,
                reasons);
        }

        EqualBenefitRolloutComparison.Comparison? equalBenefit = null;

        if (lowerConcentrationAlternative is not null)
        {
            OperationalScenario alternativeBaseline =
                NormalizeContingencyBaseline(lowerConcentrationAlternative.Scenario);
            OperationalConcentrationReview? proposedConcentration = concentration;
            OperationalConcentrationReview? alternativeConcentration =
                OperationalDependencyConcentration.Assess(scope, scope, alternativeBaseline, contingencies);

            if (proposedConcentration is not null && alternativeConcentration is not null)
            {
                equalBenefit = EqualBenefitRolloutComparison.Compare(
                    scope,
                    proposedConcentration,
                    lowerConcentrationAlternative.EqualBenefitScore,
                    alternativeConcentration,
                    lowerConcentrationAlternative.EqualBenefitScore);
            }

            if (equalBenefit == EqualBenefitRolloutComparison.Comparison.PreferRight)
            {
                reasons.Add("FND-149: equal-benefit alternative preferred on availability; hold primary rollout.");

                return new Review(
                    Verdict.Hold,
                    scope,
                    operationalSafety,
                    concentration,
                    equalBenefit,
                    counterfactual,
                    reasons);
            }
        }

        if (operationalSafety.Decision == OperationalSafety.Unknown)
        {
            reasons.Add("FND-149: operational safety Unknown; eligible only with explicit hold posture.");

            return new Review(
                Verdict.Hold,
                scope,
                operationalSafety,
                concentration,
                equalBenefit,
                counterfactual,
                reasons);
        }

        reasons.Add("FND-149: second-order operational checks passed within bounded evidence.");

        return new Review(
            Verdict.Eligible,
            scope,
            operationalSafety,
            concentration,
            equalBenefit,
            counterfactual,
            reasons);
    }

    private static OperationalScenario NormalizeContingencyBaseline(OperationalScenario scenario)
    {
        if (scenario.Removed.Count == 0)
        {
            return scenario;
        }

        return scenario with { Removed = Array.Empty<string>() };
    }
}
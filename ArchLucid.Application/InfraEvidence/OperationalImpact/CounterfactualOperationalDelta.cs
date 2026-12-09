namespace ArchLucid.Application.InfraEvidence.OperationalImpact;

/// <summary>FND-147 counterfactual second-order security and resilience deltas between two bounded scenarios.</summary>
public static class CounterfactualOperationalDelta
{
    public sealed record Review(
        OperationalImpactAssessment BaselineAssessment,
        OperationalImpactAssessment ProposedAssessment,
        OperationalSafetyReview BaselineSafety,
        OperationalSafetyReview ProposedSafety,
        int CriticalOutageDeltaMin,
        int CriticalOutageDeltaMax,
        bool IntroducedUnsafeDecision,
        IReadOnlyList<string> ServicesWithChangedAvailability);

    public static Review Compare(OperationalScenario baseline, OperationalScenario proposed, OperationalSafetyPolicy policy)
    {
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

        OperationalImpactAssessment baselineAssessment = OperationalImpactEvaluator.Assess(baseline);
        OperationalImpactAssessment proposedAssessment = OperationalImpactEvaluator.Assess(proposed);
        OperationalSafetyReview baselineSafety = OperationalImpactEvaluator.Review(baselineAssessment, policy);
        OperationalSafetyReview proposedSafety = OperationalImpactEvaluator.Review(proposedAssessment, policy);

        int deltaMin = proposedAssessment.MinimumCriticalOutages - baselineAssessment.MinimumCriticalOutages;
        int deltaMax = proposedAssessment.MaximumCriticalOutages - baselineAssessment.MaximumCriticalOutages;

        bool introducedUnsafe =
            baselineSafety.Decision != OperationalSafety.Unsafe
            && proposedSafety.Decision == OperationalSafety.Unsafe;

        IReadOnlyList<string> changedServices = CollectChangedAvailability(baselineAssessment, proposedAssessment);

        return new Review(
            baselineAssessment,
            proposedAssessment,
            baselineSafety,
            proposedSafety,
            deltaMin,
            deltaMax,
            introducedUnsafe,
            changedServices);
    }

    private static IReadOnlyList<string> CollectChangedAvailability(
        OperationalImpactAssessment baseline,
        OperationalImpactAssessment proposed)
    {
        HashSet<string> serviceIds = new HashSet<string>(StringComparer.Ordinal);
        serviceIds.UnionWith(baseline.Services.Keys);
        serviceIds.UnionWith(proposed.Services.Keys);

        List<string> changed = new List<string>();

        foreach (string serviceId in serviceIds.OrderBy(static id => id, StringComparer.Ordinal))
        {
            baseline.Services.TryGetValue(serviceId, out OperationalAvailability baselineState);
            proposed.Services.TryGetValue(serviceId, out OperationalAvailability proposedState);

            if (baselineState != proposedState)
            {
                changed.Add(serviceId);
            }
        }

        return changed;
    }
}
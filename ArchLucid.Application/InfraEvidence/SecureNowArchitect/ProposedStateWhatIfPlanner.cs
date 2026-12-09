using ArchLucid.Application.InfraEvidence.OperationalImpact;
using ArchLucid.Contracts.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

/// <summary>Thin proposed-vs-observed SecureNow path comparison slice (TB-2412).</summary>
public static class ProposedStateWhatIfPlanner
{
    public static ProposedStateWhatIfResult ComparePathCounts(
        int observedSecureNowPathCount,
        int proposedSecureNowPathCount,
        string changedPremise,
        string? limitation = null)
    {
        if (observedSecureNowPathCount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(observedSecureNowPathCount));
        }

        if (proposedSecureNowPathCount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(proposedSecureNowPathCount));
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(changedPremise);

        ProposedStateWhatIfDimensionDelta delta = new()
        {
            Dimension = "SecureNowPathCount",
            ObservedPathCount = observedSecureNowPathCount,
            ProposedPathCount = proposedSecureNowPathCount,
            ChangedPremise = changedPremise.Trim(),
            Limitation = string.IsNullOrWhiteSpace(limitation) ? string.Empty : limitation.Trim(),
        };

        return new ProposedStateWhatIfResult { Deltas = [delta] };
    }

    public static ProposedStateWhatIfResult CompareOperational(
        OperationalScenario baseline,
        OperationalScenario proposed,
        OperationalSafetyPolicy policy,
        string changedPremise,
        IReadOnlyList<ProposedStateWhatIfDimensionDelta>? additionalDeltas = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(changedPremise);

        CounterfactualOperationalDelta.Review review = CounterfactualOperationalDelta.Compare(baseline, proposed, policy);
        ProposedStateWhatIfOperationalSummary operational = new()
        {
            BaselineMaximumCriticalOutages = review.BaselineAssessment.MaximumCriticalOutages,
            ProposedMaximumCriticalOutages = review.ProposedAssessment.MaximumCriticalOutages,
            IntroducedUnsafeOperationalDecision = review.IntroducedUnsafeDecision,
            BaselineSafetyDecision = review.BaselineSafety.Decision.ToString(),
            ProposedSafetyDecision = review.ProposedSafety.Decision.ToString(),
            ChangedPremise = changedPremise.Trim(),
        };

        List<ProposedStateWhatIfDimensionDelta> deltas = additionalDeltas is { Count: > 0 }
            ? new List<ProposedStateWhatIfDimensionDelta>(additionalDeltas)
            : new List<ProposedStateWhatIfDimensionDelta>();

        return new ProposedStateWhatIfResult
        {
            Deltas = deltas.AsReadOnly(),
            Operational = operational,
        };
    }

    public static ProposedStateWhatIfResult ComparePrivilegeConcentration(
        IReadOnlyList<CounterfactualPrivilegeConcentrationDelta.PrivilegedGrant> baseline,
        IReadOnlyList<CounterfactualPrivilegeConcentrationDelta.PrivilegedGrant> proposed,
        string changedPremise)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(changedPremise);

        CounterfactualPrivilegeConcentrationDelta.Review review =
            CounterfactualPrivilegeConcentrationDelta.Compare(baseline, proposed);

        return new ProposedStateWhatIfResult
        {
            Privilege = new ProposedStateWhatIfPrivilegeSummary
            {
                BaselineConcentratedPrincipalCount = review.BaselineConcentratedPrincipalCount,
                ProposedConcentratedPrincipalCount = review.ProposedConcentratedPrincipalCount,
                IntroducedConcentratedPrincipals = review.IntroducedConcentratedPrincipals,
                ChangedPremise = changedPremise.Trim(),
            },
        };
    }

    public static ProposedStateWhatIfResult CompareSecurityPosture(
        int observedSecureNowPathCount,
        int proposedSecureNowPathCount,
        OperationalScenario operationalBaseline,
        OperationalScenario operationalProposed,
        OperationalSafetyPolicy operationalPolicy,
        IReadOnlyList<CounterfactualPrivilegeConcentrationDelta.PrivilegedGrant> privilegeBaseline,
        IReadOnlyList<CounterfactualPrivilegeConcentrationDelta.PrivilegedGrant> privilegeProposed,
        string changedPremise)
    {
        ProposedStateWhatIfResult path = ComparePathCounts(observedSecureNowPathCount, proposedSecureNowPathCount, changedPremise);
        ProposedStateWhatIfResult operational = CompareOperational(
            operationalBaseline,
            operationalProposed,
            operationalPolicy,
            changedPremise,
            path.Deltas);
        ProposedStateWhatIfResult privilege = ComparePrivilegeConcentration(privilegeBaseline, privilegeProposed, changedPremise);

        return new ProposedStateWhatIfResult
        {
            Deltas = operational.Deltas,
            Operational = operational.Operational,
            Privilege = privilege.Privilege,
        };
    }
}
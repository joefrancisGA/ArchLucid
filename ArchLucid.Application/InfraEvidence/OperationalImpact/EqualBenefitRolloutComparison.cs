using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.InfraEvidence.OperationalImpact;

/// <summary>Availability-only comparison of two equal-benefit advisory plans, not a safety approval.</summary>
internal static class EqualBenefitRolloutComparison
{
    internal enum Comparison { Inconclusive, Equivalent, PreferLeft, PreferRight }

    internal static Comparison Compare(ProjectSnapshotScopeKey scope,
        OperationalConcentrationReview left, int leftBenefit,
        OperationalConcentrationReview right, int rightBenefit)
    {
        if (left.Scope != scope || right.Scope != scope || !left.CompleteTopology || !right.CompleteTopology
            || leftBenefit < 0 || leftBenefit != rightBenefit || left.Cases.Count == 0
            || left.Cases.Count != right.Cases.Count)
            return Comparison.Inconclusive;

        bool leftBetter = false, rightBetter = false;
        for (var i = 0; i < left.Cases.Count; i++)
        {
            var a = left.Cases[i];
            var b = right.Cases[i];
            if (!a.UnavailableDependencies.ToHashSet(StringComparer.Ordinal).SetEquals(b.UnavailableDependencies)
                || a.PossibleNewCriticalOutages.Count > 0 || b.PossibleNewCriticalOutages.Count > 0)
                return Comparison.Inconclusive;

            // No substitution of one affected critical service for another.
            var aOutages = a.DefiniteNewCriticalOutages.ToHashSet(StringComparer.Ordinal);
            var bOutages = b.DefiniteNewCriticalOutages.ToHashSet(StringComparer.Ordinal);
            leftBetter |= !bOutages.IsSubsetOf(aOutages);
            rightBetter |= !aOutages.IsSubsetOf(bOutages);
            if (leftBetter && rightBetter)
                return Comparison.Inconclusive;
        }
        return leftBetter ? Comparison.PreferLeft : rightBetter ? Comparison.PreferRight : Comparison.Equivalent;
    }
}

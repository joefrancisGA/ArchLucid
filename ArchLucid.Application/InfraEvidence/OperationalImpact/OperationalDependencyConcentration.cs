using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.InfraEvidence.OperationalImpact;

internal sealed record OperationalDependencyContingency(IReadOnlyList<string> DependencyIds);
internal sealed record OperationalConcentrationCase(IReadOnlyList<string> UnavailableDependencies,
    IReadOnlyList<string> DefiniteNewCriticalOutages, IReadOnlyList<string> PossibleNewCriticalOutages);
internal sealed record OperationalConcentrationReview(ProjectSnapshotScopeKey Scope, bool CompleteTopology,
    IReadOnlyList<OperationalConcentrationCase> Cases);

/// <summary>
/// Bounded availability-only analysis of explicit N-1 and selective N-2 cases on one
/// caller-authorized snapshot. Uses the existing dependency evaluator, not an inferred graph.
/// </summary>
internal static class OperationalDependencyConcentration
{
    internal static OperationalConcentrationReview? Assess(ProjectSnapshotScopeKey expected,
        ProjectSnapshotScopeKey source, OperationalScenario baseline, IReadOnlyList<OperationalDependencyContingency> cases)
    {
        if (expected != source || baseline.Removed.Count != 0 || cases.Count is < 1 or > 24)
            return null;

        var ids = baseline.Nodes.Select(node => node.Id).ToHashSet(StringComparer.Ordinal);
        var evaluated = new List<OperationalConcentrationCase>();
        foreach (var row in cases)
        {
            var candidates = row.DependencyIds;
            if (candidates.Count is < 1 or > 2 || candidates.Any(id => !ids.Contains(id))
                || candidates.Distinct(StringComparer.Ordinal).Count() != candidates.Count)
            {
                return null;
            }
        }

        var before = OperationalImpactEvaluator.Assess(baseline);
        var critical = baseline.Nodes.Where(node => node.Critical).Select(node => node.Id).Order(StringComparer.Ordinal).ToArray();
        var seen = new HashSet<(string, string?)>();
        foreach (var row in cases)
        {
            var unavailable = row.DependencyIds.Order(StringComparer.Ordinal).ToArray();
            if (!seen.Add((unavailable[0], unavailable.Length == 2 ? unavailable[1] : null)))
                return null;

            var after = OperationalImpactEvaluator.Assess(baseline with { Removed = unavailable });
            var definite = critical.Where(id => before.Services[id] == OperationalAvailability.Available
                && after.Services[id] == OperationalAvailability.Unavailable).ToArray();
            var possible = critical.Where(id => before.Services[id] != OperationalAvailability.Unavailable
                && after.Services[id] != OperationalAvailability.Available
                && after.Services[id] != OperationalAvailability.Unavailable).ToArray();
            evaluated.Add(new(Array.AsReadOnly(unavailable), Array.AsReadOnly(definite), Array.AsReadOnly(possible)));
        }

        return new(expected, baseline.TopologyComplete, evaluated.AsReadOnly());
    }
}

using ArchLucid.Core.InfraEvidence;

namespace ArchLucid.Application.OperationalDependencies;

/// <summary>Compares dependencies of two authorized service routes. Missing observations never establish redundancy.</summary>
/// <summary>FND-146 evidence-bound failure-domain and shared trust dependency comparison.</summary>
public static class FailureDomainIndependence
{
    public enum Kind { Dns, Identity, Network, Region, ControlPlane, KeyManagement }
    public enum Verdict { Unknown, Shared, IndependentWithinCoverage }
    public sealed record Domain(Kind Kind, string Id);
    public sealed record Route(OperationalDependencyScope Scope, Guid SnapshotId, string RouteId,
        IReadOnlyList<Domain> Dependencies, IReadOnlyList<Kind> VerifiedClasses);
    public sealed record Result(Verdict State, IReadOnlyList<Domain> Shared, IReadOnlyList<Kind> MissingCoverage);

    public static Result Compare(OperationalDependencyScope scope, Guid snapshotId, Route left, Route right,
        IReadOnlyList<Kind> required)
    {
        if (!scope.IsComplete || snapshotId == Guid.Empty || required.Count is < 1 or > 6
            || required.Any(k => !Enum.IsDefined(k)) || required.Distinct().Count() != required.Count
            || !Accept(left) || !Accept(right) || left.RouteId == right.RouteId)
            return new(Verdict.Unknown, [], []);

        var wanted = required.ToHashSet();
        var common = left.Dependencies.Intersect(right.Dependencies)
            .Where(d => wanted.Contains(d.Kind) && left.VerifiedClasses.Contains(d.Kind) && right.VerifiedClasses.Contains(d.Kind))
            .OrderBy(d => d.Kind).ThenBy(d => d.Id, StringComparer.Ordinal).ToArray();
        var missing = required.Where(k => !left.VerifiedClasses.Contains(k) || !right.VerifiedClasses.Contains(k)).ToArray();
        return new(common.Length > 0 ? Verdict.Shared
            : missing.Length > 0 ? Verdict.Unknown : Verdict.IndependentWithinCoverage, common, missing);

        bool Accept(Route route) => route.Scope == scope && route.SnapshotId == snapshotId
            && Token(route.RouteId) && route.Dependencies.Count <= 128 && route.VerifiedClasses.Count <= 6
            && route.VerifiedClasses.All(k => Enum.IsDefined(k))
            && route.Dependencies.All(d => d is not null && Enum.IsDefined(d.Kind) && Token(d.Id));
    }

    /// <summary>The mounted graph can identify recorded shared domains, but edge absence never proves independence.</summary>
    public static Result InspectRecordedGraph(OperationalDependencyGraph graph, string primaryNode, string standbyNode)
    {
        ArgumentNullException.ThrowIfNull(graph);
        Kind[] required = [Kind.Dns, Kind.Identity];
        if (!graph.Scope.IsComplete || graph.Snapshot.SnapshotId == Guid.Empty
            || !Token(primaryNode) || !Token(standbyNode) || primaryNode == standbyNode
            || !graph.Nodes.Any(node => node.Id == primaryNode) || !graph.Nodes.Any(node => node.Id == standbyNode)
            || graph.Edges.Count > 4_096)
            return new(Verdict.Unknown, [], required);

        IEnumerable<Domain> Recorded(string node) => graph.Edges
            .Where(edge => edge.DependentId == node && edge.Evidence.Source == graph.Snapshot
                && edge.Evidence.Provenance == ProvenanceKind.ObservedFact && Token(edge.Evidence.RecordKey)
                && edge.Semantics.Requirement == OperationalDependencyRequirement.Required
                && edge.Semantics.Alternative == OperationalDependencyAlternative.Unspecified
                && string.IsNullOrWhiteSpace(edge.Semantics.ActivationCondition)
                && Token(edge.DependencyId)
                && edge.Kind is OperationalDependencyKind.DnsConfiguration or OperationalDependencyKind.Identity)
            .Select(edge => new Domain(edge.Kind == OperationalDependencyKind.Identity ? Kind.Identity : Kind.Dns,
                edge.DependencyId));

        var shared = Recorded(primaryNode).Intersect(Recorded(standbyNode))
            .OrderBy(domain => domain.Kind).ThenBy(domain => domain.Id, StringComparer.Ordinal).ToArray();
        return new(shared.Length > 0 ? Verdict.Shared : Verdict.Unknown, shared, required);
    }

    private static bool Token(string? value) => value is { Length: > 0 and <= 256 }
        && !string.IsNullOrWhiteSpace(value) && value == value.Trim() && !value.Any(char.IsControl);
}

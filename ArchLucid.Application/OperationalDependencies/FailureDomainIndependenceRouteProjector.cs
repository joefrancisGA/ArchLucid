using ArchLucid.Core.InfraEvidence;

namespace ArchLucid.Application.OperationalDependencies;

internal static class FailureDomainIndependenceRouteProjector
{
    internal static FailureDomainIndependence.Route? TryProjectRoute(
        OperationalDependencyGraph graph,
        string routeId,
        IReadOnlyList<FailureDomainIndependence.Kind> verifiedClasses)
    {
        ArgumentNullException.ThrowIfNull(graph);

        if (!graph.Scope.IsComplete
            || graph.Snapshot.SnapshotId == Guid.Empty
            || string.IsNullOrWhiteSpace(routeId)
            || !graph.Nodes.Any(node => node.Id == routeId))
        {
            return null;
        }

        List<FailureDomainIndependence.Domain> dependencies = graph.Edges
            .Where(edge => edge.DependentId == routeId
                && edge.Evidence.Source == graph.Snapshot
                && edge.Evidence.Provenance == ProvenanceKind.ObservedFact
                && edge.Semantics.Requirement == OperationalDependencyRequirement.Required
                && edge.Semantics.Alternative == OperationalDependencyAlternative.Unspecified
                && string.IsNullOrWhiteSpace(edge.Semantics.ActivationCondition))
            .Select(MapDomain)
            .Where(domain => domain is not null)
            .Select(domain => domain!)
            .Distinct()
            .OrderBy(domain => domain.Kind)
            .ThenBy(domain => domain.Id, StringComparer.Ordinal)
            .ToList();

        return new FailureDomainIndependence.Route(
            graph.Scope,
            graph.Snapshot.SnapshotId,
            routeId,
            dependencies,
            verifiedClasses.ToArray());
    }

    private static FailureDomainIndependence.Domain? MapDomain(OperationalDependencyEdge edge) =>
        edge.Kind switch
        {
            OperationalDependencyKind.DnsConfiguration => new(FailureDomainIndependence.Kind.Dns, edge.DependencyId),
            OperationalDependencyKind.Identity => new(FailureDomainIndependence.Kind.Identity, edge.DependencyId),
            OperationalDependencyKind.NetworkAttachment => new(FailureDomainIndependence.Kind.Network, edge.DependencyId),
            OperationalDependencyKind.PrivateEndpointTarget => new(FailureDomainIndependence.Kind.Network, edge.DependencyId),
            _ => null,
        };
}
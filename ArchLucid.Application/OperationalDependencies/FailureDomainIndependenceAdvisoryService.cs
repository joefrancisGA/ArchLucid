using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.InfraEvidence;

namespace ArchLucid.Application.OperationalDependencies;

/// <summary>FND-146 advisory projection over mounted operational dependency graphs.</summary>
public static class FailureDomainIndependenceAdvisoryService
{
    public static FailureDomainIndependenceAdvisoryResponse? TryEvaluateRecordedGraph(
        OperationalDependencyGraph? graph,
        string primaryNodeId,
        string standbyNodeId)
    {
        if (graph is null)
        {
            return null;
        }

        FailureDomainIndependence.Result result =
            FailureDomainIndependence.InspectRecordedGraph(graph, primaryNodeId, standbyNodeId);

        return new FailureDomainIndependenceAdvisoryResponse
        {
            Verdict = MapVerdict(result.State),
            SharedDependencies = result.Shared
                .Select(domain => new FailureDomainSharedDependencyReceipt
                {
                    Kind = MapKind(domain.Kind),
                    DependencyId = domain.Id,
                })
                .ToList(),
            MissingCoverageClasses = result.MissingCoverage.Select(MapKind).Order(StringComparer.Ordinal).ToList(),
            AuthorizesExecution = false,
        };
    }

    private static string MapVerdict(FailureDomainIndependence.Verdict verdict) =>
        verdict switch
        {
            FailureDomainIndependence.Verdict.Shared => "shared",
            FailureDomainIndependence.Verdict.IndependentWithinCoverage => "independent_within_coverage",
            _ => "unknown",
        };

    private static string MapKind(FailureDomainIndependence.Kind kind) =>
        kind switch
        {
            FailureDomainIndependence.Kind.Dns => "dns",
            FailureDomainIndependence.Kind.Identity => "identity",
            FailureDomainIndependence.Kind.Network => "network",
            FailureDomainIndependence.Kind.Region => "region",
            FailureDomainIndependence.Kind.ControlPlane => "control_plane",
            FailureDomainIndependence.Kind.KeyManagement => "key_management",
            _ => "unknown",
        };
}
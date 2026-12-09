using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.InfraEvidence;

namespace ArchLucid.Application.OperationalDependencies;

/// <summary>FND-146 advisory projection over mounted operational dependency graphs.</summary>
public static class FailureDomainIndependenceAdvisoryService
{
    private static readonly FailureDomainIndependence.Kind[] DefaultRequired =
    [
        FailureDomainIndependence.Kind.Dns,
        FailureDomainIndependence.Kind.Identity,
    ];

    public static FailureDomainIndependenceAdvisoryResponse? TryEvaluateRecordedGraph(
        OperationalDependencyGraph? graph,
        string primaryNodeId,
        string standbyNodeId,
        IReadOnlyList<string>? requiredClassTokens = null)
    {
        if (graph is null)
        {
            return null;
        }

        IReadOnlyList<FailureDomainIndependence.Kind> required = NormalizeRequired(ParseKinds(requiredClassTokens));
        FailureDomainIndependence.Result result = required.SequenceEqual(DefaultRequired)
            ? FailureDomainIndependence.InspectRecordedGraph(graph, primaryNodeId, standbyNodeId)
            : CompareProjectedRoutes(graph, primaryNodeId, standbyNodeId, required);

        return Map(result);
    }

    private static FailureDomainIndependence.Result CompareProjectedRoutes(
        OperationalDependencyGraph graph,
        string primaryNodeId,
        string standbyNodeId,
        IReadOnlyList<FailureDomainIndependence.Kind> required)
    {
        FailureDomainIndependence.Route? left =
            FailureDomainIndependenceRouteProjector.TryProjectRoute(graph, primaryNodeId, required);
        FailureDomainIndependence.Route? right =
            FailureDomainIndependenceRouteProjector.TryProjectRoute(graph, standbyNodeId, required);

        if (left is null || right is null)
        {
            return new FailureDomainIndependence.Result(
                FailureDomainIndependence.Verdict.Unknown,
                [],
                required.ToArray());
        }

        return FailureDomainIndependence.Compare(graph.Scope, graph.Snapshot.SnapshotId, left, right, required);
    }

    public static IReadOnlyList<string> ParseRequiredClasses(string? requiredClasses)
    {
        if (string.IsNullOrWhiteSpace(requiredClasses))
        {
            return ["dns", "identity"];
        }

        List<string> parsed = [];

        foreach (string token in requiredClasses.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            string normalized = token.ToLowerInvariant() switch
            {
                "dns" => "dns",
                "identity" => "identity",
                "network" => "network",
                "region" => "region",
                "control_plane" or "controlplane" => "control_plane",
                "key_management" or "keymanagement" => "key_management",
                _ => string.Empty,
            };

            if (normalized.Length > 0 && !parsed.Contains(normalized, StringComparer.Ordinal))
            {
                parsed.Add(normalized);
            }
        }

        return parsed.Count == 0 ? ["dns", "identity"] : parsed;
    }

    private static IReadOnlyList<FailureDomainIndependence.Kind> ParseKinds(IReadOnlyList<string>? tokens)
    {
        if (tokens is null || tokens.Count == 0)
        {
            return DefaultRequired;
        }

        List<FailureDomainIndependence.Kind> parsed = [];

        foreach (string token in tokens)
        {
            FailureDomainIndependence.Kind? kind = token.ToLowerInvariant() switch
            {
                "dns" => FailureDomainIndependence.Kind.Dns,
                "identity" => FailureDomainIndependence.Kind.Identity,
                "network" => FailureDomainIndependence.Kind.Network,
                "region" => FailureDomainIndependence.Kind.Region,
                "control_plane" or "controlplane" => FailureDomainIndependence.Kind.ControlPlane,
                "key_management" or "keymanagement" => FailureDomainIndependence.Kind.KeyManagement,
                _ => null,
            };

            if (kind is not null && !parsed.Contains(kind.Value))
            {
                parsed.Add(kind.Value);
            }
        }

        return parsed.Count == 0 ? DefaultRequired : parsed;
    }

    private static IReadOnlyList<FailureDomainIndependence.Kind> NormalizeRequired(
        IReadOnlyList<FailureDomainIndependence.Kind> requiredClasses) =>
        requiredClasses is { Count: > 0 and <= 6 } ? requiredClasses : DefaultRequired;

    private static FailureDomainIndependenceAdvisoryResponse Map(FailureDomainIndependence.Result result) =>
        new()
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
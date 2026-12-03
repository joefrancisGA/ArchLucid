using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.AzureExtractor;
using ArchLucid.Core.InfraEvidence;

namespace ArchLucid.Application.OperationalDependencies;

public sealed record OperationalPrivateRouteReceiptContext(
    Guid TenantId, Guid WorkspaceId, Guid ProjectId, Guid SnapshotId, string SnapshotVersion, string ServiceId, string Environment);

/// <summary>A positive, independently authenticated private client flow. It does not attest that alternatives are absent.</summary>
public sealed record OperationalPrivateRouteReceipt(
    OperationalPrivateRouteReceiptContext Context, AzurePrivateFlow Flow, DateTimeOffset ObservedAt,
    string? ResolverZoneArmId, string? ResolverNetworkArmId, string EvidenceId);

/// <summary>Server-owned source that authenticates and verifies its observations before returning a receipt.</summary>
public interface IOperationalPrivateRouteReceiptSource
{
    Task<OperationalPrivateRouteReceipt?> ReadAsync(OperationalPrivateRouteReceiptContext context, CancellationToken cancellationToken);
}

/// <summary>Adapts a verified receipt to the existing counterfactual evaluators without widening their evidence claims.</summary>
public sealed class OperationalRouteEvidenceReader(IOperationalPrivateRouteReceiptSource source, TimeProvider clock,
    IOperationalRouteSetReceiptSource? routeSets = null)
{
    public static TimeSpan MaximumObservationAge => TimeSpan.FromMinutes(15);

    public async Task<OperationalPublicAccessImpact?> EvaluatePublicAccessAsync(OperationalDependencyGraph graph,
        OperationalDependencyCoverageRequest request, OperationalDependencyCoverageAssessment coverage, string targetId,
        CancellationToken cancellationToken)
    {
        if (!OperationalDatastorePublicAccessCapture.IsSupportedStorageId(targetId))
            return null;

        bool hasTarget = graph.DatastoreAccess?.ContainsKey(targetId) == true;
        var receipt = hasTarget ? await ReadAsync(graph, request, coverage, cancellationToken) : null;
        List<DatastoreRouteWitness> witnesses = [];
        if (receipt is not null && ArmKey(receipt.Flow.TargetArmId) == targetId)
            witnesses.Add(new(graph.Scope, graph.Snapshot, request.ServiceId, ArmKey(receipt.Flow.SourceArmId),
                targetId, request.Environment, request.FromUtc, request.ToUtc, DatastoreRouteFinding.Private,
                receipt.EvidenceId, false, AzurePrivateConnectivityState.Verified));

        if (hasTarget && await ReadRouteSetAsync(graph, request, coverage, cancellationToken) is { } routes)
        {
            foreach (var observed in routes.Where(o => o.LinkId is null && o.TargetId == targetId))
            {
                if (observed.IndependentPrivateRouteObserved)
                    witnesses.Add(new(graph.Scope, graph.Snapshot, request.ServiceId, observed.ClientId,
                        targetId, request.Environment, request.FromUtc, request.ToUtc, DatastoreRouteFinding.Private,
                        observed.EvidenceId, false, AzurePrivateConnectivityState.Verified));
                if (observed.PublicRouteObserved && observed.AllRoutesAccountedFor && !observed.IndependentPrivateRouteObserved)
                    witnesses.Add(new(graph.Scope, graph.Snapshot, request.ServiceId, observed.ClientId,
                        targetId, request.Environment, request.FromUtc, request.ToUtc, DatastoreRouteFinding.PublicOnly,
                        observed.EvidenceId, true));
            }
        }

        return OperationalPublicAccessSimulation.Evaluate(graph, request, coverage, targetId, witnesses, cancellationToken);
    }

    public async Task<OperationalPrivateDnsLinkImpact?> EvaluateDnsAsync(OperationalDependencyGraph graph,
        OperationalDependencyCoverageRequest request, OperationalDependencyCoverageAssessment coverage, string linkId,
        string? publicAccessTarget, CancellationToken cancellationToken)
    {
        var capture = graph.PrivateDnsLinks;
        List<OperationalDnsRouteWitness> witnesses = [];
        if (capture?.Selected is { } link && link.Id == linkId && capture.Source == graph.Snapshot
            && (publicAccessTarget is null || capture.Datastores.Contains(publicAccessTarget)))
        {
            var receipt = await ReadAsync(graph, request, coverage, cancellationToken);
            (string Client, string Store, string Evidence)? selected = null;
            if (receipt is not null)
            {
                string endpointId = ArmKey(receipt.Flow.EndpointArmId);
                string clientId = ArmKey(receipt.Flow.SourceArmId);
                string targetId = ArmKey(receipt.Flow.TargetArmId);
                if ((publicAccessTarget is null || targetId == publicAccessTarget)
                    && receipt.ResolverZoneArmId is { } zone && ArmKey(zone) == link.ZoneId
                    && receipt.ResolverNetworkArmId is { } vnet && ArmKey(vnet) == link.NetworkId
                    && capture.NetworkClients.Contains(clientId) && capture.EndpointTargets.Contains((endpointId, targetId)))
                    selected = (clientId, targetId, receipt.EvidenceId);
            }

            var routes = await ReadRouteSetAsync(graph, request, coverage, cancellationToken);
            bool selectedMatched = false;
            foreach (var observed in routes.Where(o => o.LinkId == linkId && capture.Datastores.Contains(o.TargetId)
                && capture.NetworkClients.Contains(o.ClientId) && (publicAccessTarget is null || o.TargetId == publicAccessTarget)))
            {
                bool selectedVerified = selected is { } same && same.Client == observed.ClientId && same.Store == observed.TargetId;
                selectedMatched |= selectedVerified;
                if (selectedVerified && observed.SelectedResolverExcluded)
                    continue; // Neither conflicting observation may upgrade the route.

                bool complete = observed.AllRoutesAccountedFor && (selectedVerified || observed.SelectedResolverExcluded);
                var combined = new OperationalDnsRouteWitness(graph.Scope, graph.Snapshot, request.ServiceId, request.Environment,
                    request.FromUtc, request.ToUtc, linkId, observed.ClientId, observed.TargetId,
                    selectedVerified ? AzurePrivateConnectivityState.Verified : null,
                    observed.IndependentPrivateRouteObserved ? AzurePrivateConnectivityState.Verified : null,
                    observed.PublicRouteObserved, complete, observed.EvidenceId);
                witnesses.Add(combined);
                if (selectedVerified && selected is { } verified)
                    witnesses.Add(combined with { RecordId = verified.Evidence });
            }

            if (!selectedMatched && selected is { } positive)
                witnesses.Add(new(graph.Scope, graph.Snapshot, request.ServiceId, request.Environment, request.FromUtc, request.ToUtc,
                    linkId, positive.Client, positive.Store, AzurePrivateConnectivityState.Verified, null, false, false, positive.Evidence));
        }

        return OperationalPrivateDnsLinkSimulation.Evaluate(graph, request, coverage, linkId, publicAccessTarget, witnesses, cancellationToken);
    }

    private async Task<IReadOnlyList<OperationalRouteSetObservation>> ReadRouteSetAsync(OperationalDependencyGraph graph,
        OperationalDependencyCoverageRequest request, OperationalDependencyCoverageAssessment coverage, CancellationToken ct)
    {
        if (routeSets is null || !graph.Scope.IsComplete || graph.Snapshot.Source != OperationalDependencySource.AzureInventory
            || !OperationalPublicAccessSimulation.CoverageMatches(graph, request, coverage)
            || !OperationalDependencyCoverageEvaluator.IsInWindow(graph.Snapshot, request)
            || OperationalDependencyCoverageEvaluator.AsUtc(graph.Snapshot.RecordedUtc) is not { } captured
            || string.IsNullOrWhiteSpace(graph.Snapshot.SourceVersion))
            return [];

        var context = new OperationalPrivateRouteReceiptContext(graph.Scope.TenantId, graph.Scope.WorkspaceId,
            graph.Scope.ProjectId, graph.Snapshot.SnapshotId, graph.Snapshot.SourceVersion, request.ServiceId, request.Environment);
        var receipt = await routeSets.ReadAsync(context, ct);
        ct.ThrowIfCancellationRequested();
        DateTimeOffset now = clock.GetUtcNow();
        if (receipt is null || receipt.Context != context || receipt.FromUtc != request.FromUtc || receipt.ToUtc != request.ToUtc
            || receipt.ObservedAt < captured || receipt.ObservedAt - captured > MaximumObservationAge
            || receipt.ObservedAt < request.FromUtc || receipt.ObservedAt > request.ToUtc || receipt.ObservedAt > now
            || receipt.ExpiresAt <= now || receipt.ExpiresAt - receipt.ObservedAt > MaximumObservationAge
            || receipt.Observations is not { Count: > 0 and <= 32 })
            return [];

        var nodes = graph.Nodes.ToLookup(node => node.Id, StringComparer.Ordinal);
        if (receipt.Observations.Any(o => o is null || o.ClientId is not { Length: > 4 and <= 2048 }
                || !o.ClientId.StartsWith("arm:/subscriptions/", StringComparison.Ordinal)
                || o.TargetId is not { Length: > 4 and <= 2048 } || !OperationalDatastorePublicAccessCapture.IsSupportedStorageId(o.TargetId)
                || o.LinkId is not null && (o.LinkId.Length != 64 || !o.LinkId.All(char.IsAsciiHexDigit))
                || o.EvidenceId is not { Length: > 0 and <= 512 } || o.EvidenceId.Any(char.IsControl)
                || !nodes[o.ClientId].Any(n => n.Kind is OperationalDependencyNodeKind.Application or OperationalDependencyNodeKind.Infrastructure)
                || !nodes[o.TargetId].Any(n => n.Kind == OperationalDependencyNodeKind.Data))
            || receipt.Observations.GroupBy(o => (o.ClientId, o.TargetId, o.LinkId)).Any(g => g.Count() != 1))
            return [];

        return receipt.Observations;
    }

    private async Task<OperationalPrivateRouteReceipt?> ReadAsync(OperationalDependencyGraph graph,
        OperationalDependencyCoverageRequest request, OperationalDependencyCoverageAssessment coverage, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        if (!graph.Scope.IsComplete || graph.Snapshot.Source != OperationalDependencySource.AzureInventory
            || !OperationalPublicAccessSimulation.CoverageMatches(graph, request, coverage)
            || !OperationalDependencyCoverageEvaluator.IsInWindow(graph.Snapshot, request)
            || OperationalDependencyCoverageEvaluator.AsUtc(graph.Snapshot.RecordedUtc) is not { } captureTime
            || string.IsNullOrWhiteSpace(graph.Snapshot.SourceVersion))
            return null;

        var context = new OperationalPrivateRouteReceiptContext(graph.Scope.TenantId, graph.Scope.WorkspaceId, graph.Scope.ProjectId,
            graph.Snapshot.SnapshotId, graph.Snapshot.SourceVersion, request.ServiceId, request.Environment);
        var receipt = await source.ReadAsync(context, ct);
        ct.ThrowIfCancellationRequested();
        DateTimeOffset now = clock.GetUtcNow();
        if (receipt is null || receipt.Context != context || receipt.Flow.TenantId != context.TenantId
            || receipt.Flow.SnapshotId != context.SnapshotId || receipt.ObservedAt < captureTime
            || receipt.ObservedAt - captureTime > MaximumObservationAge
            || receipt.ObservedAt < request.FromUtc || receipt.ObservedAt > request.ToUtc || receipt.ObservedAt > now
            || now - receipt.ObservedAt > MaximumObservationAge || string.IsNullOrWhiteSpace(receipt.EvidenceId))
            return null;

        string clientId = ArmKey(receipt.Flow.SourceArmId);
        string endpointId = ArmKey(receipt.Flow.EndpointArmId);
        string targetId = ArmKey(receipt.Flow.TargetArmId);
        return OperationalDatastorePublicAccessCapture.IsSupportedStorageId(targetId)
            && graph.Nodes.Any(node => node.Id == clientId && (node.Kind == OperationalDependencyNodeKind.Application
                || node.Kind == OperationalDependencyNodeKind.Infrastructure))
            && graph.Edges.Any(edge => edge.DependentId == endpointId && edge.DependencyId == targetId
                && edge.Kind == OperationalDependencyKind.PrivateEndpointTarget && edge.Evidence.Source == graph.Snapshot
                && edge.Evidence.Provenance == ProvenanceKind.ObservedFact)
            ? receipt : null;
    }

    private static string ArmKey(string armId) => "arm:" + ArmResourceIdNormalizer.Normalize(armId);
}

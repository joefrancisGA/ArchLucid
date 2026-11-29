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
public sealed class OperationalRouteEvidenceReader(IOperationalPrivateRouteReceiptSource source, TimeProvider clock)
{
    public static TimeSpan MaximumObservationAge => TimeSpan.FromMinutes(15);

    public async Task<OperationalPublicAccessImpact?> EvaluatePublicAccessAsync(OperationalDependencyGraph graph,
        OperationalDependencyCoverageRequest request, OperationalDependencyCoverageAssessment coverage, string targetId,
        CancellationToken cancellationToken)
    {
        if (!OperationalDatastorePublicAccessCapture.IsSupportedStorageId(targetId))
            return null;

        var receipt = graph.DatastoreAccess?.ContainsKey(targetId) == true
            ? await ReadAsync(graph, request, coverage, cancellationToken) : null;
        DatastoreRouteWitness[] witnesses = receipt is not null && ArmKey(receipt.Flow.TargetArmId) == targetId
            ? [new(graph.Scope, graph.Snapshot, request.ServiceId, ArmKey(receipt.Flow.SourceArmId),
                targetId, request.Environment, request.FromUtc, request.ToUtc, DatastoreRouteFinding.Private,
                receipt.EvidenceId, false, AzurePrivateConnectivityState.Verified)]
            : [];
        return OperationalPublicAccessSimulation.Evaluate(graph, request, coverage, targetId, witnesses, cancellationToken);
    }

    public async Task<OperationalPrivateDnsLinkImpact?> EvaluateDnsAsync(OperationalDependencyGraph graph,
        OperationalDependencyCoverageRequest request, OperationalDependencyCoverageAssessment coverage, string linkId,
        string? publicAccessTarget, CancellationToken cancellationToken)
    {
        var capture = graph.PrivateDnsLinks;
        OperationalDnsRouteWitness[] witnesses = [];
        if (capture?.Selected is { } link && link.Id == linkId && capture.Source == graph.Snapshot
            && (publicAccessTarget is null || capture.Datastores.Contains(publicAccessTarget))
            && await ReadAsync(graph, request, coverage, cancellationToken) is { } receipt)
        {
            string endpointId = ArmKey(receipt.Flow.EndpointArmId);
            string clientId = ArmKey(receipt.Flow.SourceArmId);
            string targetId = ArmKey(receipt.Flow.TargetArmId);
            if ((publicAccessTarget is null || targetId == publicAccessTarget)
                && receipt.ResolverZoneArmId is { } zone && ArmKey(zone) == link.ZoneId
                && receipt.ResolverNetworkArmId is { } vnet && ArmKey(vnet) == link.NetworkId
                && capture.NetworkClients.Contains(clientId) && capture.EndpointTargets.Contains((endpointId, targetId)))
            {
                // One measured path says nothing about alternative routes or their dependency on this link.
                witnesses = [new(graph.Scope, graph.Snapshot, request.ServiceId, request.Environment, request.FromUtc, request.ToUtc,
                    linkId, clientId, targetId, AzurePrivateConnectivityState.Verified, null, false, false, receipt.EvidenceId)];
            }
        }

        return OperationalPrivateDnsLinkSimulation.Evaluate(graph, request, coverage, linkId, publicAccessTarget, witnesses, cancellationToken);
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

using ArchLucid.Contracts.InfraEvidence;

namespace ArchLucid.Application.OperationalDependencies;

/// <summary>Exact Azure Inventory and service interval covered by an independent DNS configuration observer.</summary>
public sealed record OperationalDnsCoverageContext(OperationalDependencyScope Scope, OperationalDependencySnapshot Source,
    string ServiceId, string Environment, DateTimeOffset FromUtc, DateTimeOffset ToUtc);

public sealed record OperationalDnsCoverageReceipt(OperationalDnsCoverageContext Context, DateTimeOffset IssuedAt,
    DateTimeOffset ExpiresAt, bool AllResolverPathsChecked, bool PermissionsVerified, bool? DependencyObserved, string EvidenceId);

/// <summary>Reads authenticated evidence provisioned outside the request. It cannot start collection.</summary>
public interface IOperationalDnsCoverageReceiptSource
{
    Task<OperationalDnsCoverageReceipt?> ReadAsync(OperationalDnsCoverageContext context, CancellationToken cancellationToken);
}

/// <summary>Admits only an exact DNS coverage receipt for the ordinary inventory report.</summary>
public sealed class OperationalDnsCoverageReader(IOperationalDnsCoverageReceiptSource source, TimeProvider clock)
{
    public static TimeSpan MaximumWindow => TimeSpan.FromMinutes(15);

    public async Task<OperationalDependencyCoverageResponse?> EvaluateAsync(OperationalDependencyGraph graph,
        OperationalDependencyCoverageRequest? request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(graph);
        cancellationToken.ThrowIfCancellationRequested();
        if (request is null || !request.Kinds.Contains(OperationalDependencyKind.DnsConfiguration)
            || !graph.Scope.IsComplete || graph.Snapshot.Source != OperationalDependencySource.AzureInventory
            || graph.Discovery is not { PartialCollection: false, PermissionGap: false, UnsupportedResources: false }
            || string.IsNullOrWhiteSpace(graph.Snapshot.SourceVersion)
            || !OperationalDependencyCoverageEvaluator.IsInWindow(graph.Snapshot, request)
            || request.ToUtc - request.FromUtc > MaximumWindow
            || !graph.Nodes.Any(node => node.Id == request.ServiceId && node.Kind == OperationalDependencyNodeKind.Application))
        {
            return OperationalDependencyCoverageEvaluator.Evaluate(graph, request, cancellationToken);
        }

        var expected = new OperationalDnsCoverageContext(graph.Scope, graph.Snapshot, request.ServiceId,
            request.Environment, request.FromUtc, request.ToUtc);
        var receipt = await source.ReadAsync(expected, cancellationToken).ConfigureAwait(false);
        cancellationToken.ThrowIfCancellationRequested();
        var now = clock.GetUtcNow();
        if (receipt is null || receipt.Context != expected || !receipt.AllResolverPathsChecked || !receipt.PermissionsVerified
            || receipt.DependencyObserved is not bool dependencyObserved || receipt.IssuedAt.Offset != TimeSpan.Zero || receipt.ExpiresAt.Offset != TimeSpan.Zero
            || receipt.IssuedAt < request.ToUtc || receipt.IssuedAt > now || receipt.IssuedAt - request.ToUtc > MaximumWindow
            || receipt.ExpiresAt <= now || receipt.ExpiresAt - receipt.IssuedAt > MaximumWindow
            || receipt.EvidenceId is not { Length: > 0 and <= 256 } || receipt.EvidenceId.Any(char.IsControl))
        {
            return OperationalDependencyCoverageEvaluator.Evaluate(graph, request, cancellationToken);
        }

        var check = new OperationalDependencyCoverageCheck(graph.Scope, graph.Snapshot, request.ServiceId, request.Environment,
            OperationalDependencyKind.DnsConfiguration, request.FromUtc, request.ToUtc, true, true,
            dependencyObserved ? OperationalDependencyCheckOutcome.Present : OperationalDependencyCheckOutcome.Absent,
            receipt.EvidenceId);
        return OperationalDependencyCoverageEvaluator.Evaluate(graph, request, [check], cancellationToken);
    }
}

using ArchLucid.Application.InfraEvidence.OperationalImpact;
using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.InfraEvidence;

using Access = ArchLucid.Core.InfraEvidence.AzureInventoryPublicNetworkAccessResolver.ObservedPublicAccess;
using ImpactNode = ArchLucid.Application.InfraEvidence.OperationalImpact.OperationalDependencyNode;

namespace ArchLucid.Application.OperationalDependencies;

internal enum DatastoreRouteFinding { PublicOnly, Private }

/// <summary>
/// Independently authenticated service-route coverage, not a serialized inventory claim.
/// Reserved for server-owned evidence adapters. HTTP input and generic graph relationships cannot create one.
/// </summary>
internal sealed record DatastoreRouteWitness(
    OperationalDependencyScope Scope, OperationalDependencySnapshot Source, string ServiceId, string ClientId,
    string TargetId, string Environment, DateTimeOffset FromUtc, DateTimeOffset ToUtc,
    DatastoreRouteFinding Finding, string EvidenceId, bool OtherRoutesRuledOut,
    AzurePrivateConnectivityState? PrivateVerification = null);

/// <summary>One read-only FND-119 scenario. Does not approve a change or infer overall topology completeness.</summary>
public static class OperationalPublicAccessSimulation
{
    private const string PublicIngress = "datastore-public-ingress";
    private const int ClientBudget = 60; // A public node plus at most two nodes per client must fit the evaluator's 128-node cap.

    public static OperationalPublicAccessImpact? Evaluate(OperationalDependencyGraph graph,
        OperationalDependencyCoverageRequest request, OperationalDependencyCoverageAssessment coverage,
        string targetId, CancellationToken cancellationToken = default) =>
        Evaluate(graph, request, coverage, targetId, [], cancellationToken);

    internal static OperationalPublicAccessImpact? Evaluate(OperationalDependencyGraph graph,
        OperationalDependencyCoverageRequest request, OperationalDependencyCoverageAssessment coverage,
        string targetId, IReadOnlyList<DatastoreRouteWitness> witnesses, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (targetId.Length > 2048 || !OperationalDatastorePublicAccessCapture.IsSupportedStorageId(targetId)
            || !CoverageMatches(graph, request, coverage))
        {
            return null;
        }

        OperationalDependencyNode? target = graph.Nodes.FirstOrDefault(node => node.Id == targetId
            && node.Kind == OperationalDependencyNodeKind.Data);
        if (target is null)
            return null;

        List<string> limits = ["modeled-not-observed", "overall-service-continuity-not-established"];
        if (coverage.Classes.Count < Enum.GetValues<OperationalDependencyKind>().Length || coverage.RelationshipsTruncated
            || coverage.Classes.Any(entry => entry.Status is not (OperationalDependencyClassCoverageStatuses.ObservedWithinScope
                or OperationalDependencyClassCoverageStatuses.NoDependencyObserved)))
        {
            limits.Add("dependency-coverage-incomplete");
        }

        OperationalDatastorePublicAccessCapture? captured = graph.DatastoreAccess?.GetValueOrDefault(targetId);
        if (captured is null || !graph.Sources.Contains(captured.Source)
            || !OperationalDependencyCoverageEvaluator.IsInWindow(captured.Source, request))
        {
            limits.Add("no-current-pinned-public-access-setting");
            return Result("insufficient-baseline-evidence", "unknown", null, [], null);
        }

        var setting = new OperationalDependencyCoverageCitation(captured.Source.SnapshotId, captured.ResourceRowId.ToString("D"),
            "publicNetworkAccess", nameof(ProvenanceKind.ObservedFact), null);
        if (captured.State == Access.Disabled)
        {
            limits.Add("already-disabled-in-capture-not-proof-of-continuity");
            return Result("already-disabled", "disabled", setting, [], null);
        }

        if (captured.State != Access.Enabled)
            return Result("insufficient-baseline-evidence", "unknown", null, [], null);

        HashSet<string> connected = GetTracedDependents(graph, request.ServiceId, targetId, cancellationToken);
        OperationalDependencyNode[] clients = graph.Nodes.Where(node => connected.Contains(node.Id)
                && (node.Id == request.ServiceId || node.Kind == OperationalDependencyNodeKind.Application))
            .OrderBy(node => node.Id, StringComparer.Ordinal).Take(ClientBudget + 1).ToArray();
        if (clients.Length > ClientBudget)
        {
            limits.Add("client-evaluation-budget-exceeded");
            return Result("budget-exceeded", "enabled", setting, [], null);
        }
        if (clients.Length == 0)
        {
            limits.Add("no-connected-clients-recorded-not-proof-of-no-impact");
            return Result("insufficient-dependency-evidence", "enabled", setting, [], null);
        }

        var model = new List<ImpactNode> { new(PublicIngress, OperationalAvailability.Available, false, []) };
        var classifications = new (string ModelId, string Path, IReadOnlyList<OperationalDependencyCoverageCitation> Citations)[clients.Length];
        for (int i = 0; i < clients.Length; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            OperationalDependencyNode client = clients[i];
            DatastoreRouteWitness[] accepted = witnesses.Where(witness => IsQualified(witness, graph, request, client.Id, targetId)).ToArray();
            bool publicOnly = accepted.Any(witness => witness.Finding == DatastoreRouteFinding.PublicOnly);
            bool privateVerified = accepted.Any(witness => witness.Finding == DatastoreRouteFinding.Private);
            string path = publicOnly == privateVerified ? "unknown" : publicOnly ? "public-only" : "verified-private";
            if (publicOnly && privateVerified && !limits.Contains("conflicting-client-route-evidence", StringComparer.Ordinal))
                limits.Add("conflicting-client-route-evidence");

            string clientKey = $"client-{i}";
            string privateKey = $"private-{i}";
            if (path != "public-only")
                model.Add(new ImpactNode(privateKey, privateVerified && !publicOnly
                    ? OperationalAvailability.Available : OperationalAvailability.Unknown, false, []));

            IReadOnlyList<string> alternatives = path switch
            {
                "public-only" => [PublicIngress],
                "verified-private" => [privateKey],
                _ => [PublicIngress, privateKey],
            };
            model.Add(new ImpactNode(clientKey, path == "unknown" ? OperationalAvailability.Unknown : OperationalAvailability.Available,
                client.Criticality == OperationalDependencyCriticality.Critical, [alternatives]));
            classifications[i] = (clientKey, path, accepted.Select(witness => new OperationalDependencyCoverageCitation(
                witness.Source.SnapshotId, witness.EvidenceId, "client-route-verification", witness.Finding.ToString(), null)).Distinct().ToArray());
        }

        if (classifications.Any(entry => entry.Path == "unknown"))
            limits.Add("one-or-more-client-routes-unknown");
        if (clients.Any(client => client.Criticality == OperationalDependencyCriticality.Unspecified))
            limits.Add("one-or-more-client-criticalities-unknown");

        // Reuse the existing evaluator rather than treating any route as a complete service graph.
        // The only edit to the proposed model is disabling the selected datastore's public ingress node.
        OperationalImpactAssessment before = OperationalImpactEvaluator.Assess(new OperationalScenario(model, [], TopologyComplete: false));
        OperationalImpactAssessment after = OperationalImpactEvaluator.Assess(new OperationalScenario(model, [PublicIngress], TopologyComplete: false));
        cancellationToken.ThrowIfCancellationRequested();
        var rows = clients.Select((client, index) =>
        {
            var item = classifications[index];
            return new OperationalPublicAccessClientImpact(client.Id, client.Label, item.Path,
                Token(before.Services[item.ModelId]), Token(after.Services[item.ModelId]), item.Citations);
        }).ToArray();
        return Result("modeled", "enabled", setting, rows,
            clients.Any(client => client.Criticality == OperationalDependencyCriticality.Critical) ? after : null);

        OperationalPublicAccessImpact Result(string status, string state, OperationalDependencyCoverageCitation? evidence,
            IReadOnlyList<OperationalPublicAccessClientImpact> modeled, OperationalImpactAssessment? impact) =>
            new(status, target.Id, target.Label, state, evidence, false, impact?.MinimumCriticalOutages,
                impact?.MaximumCriticalOutages, limits.AsReadOnly(), modeled);
    }

    internal static bool CoverageMatches(OperationalDependencyGraph graph, OperationalDependencyCoverageRequest request,
        OperationalDependencyCoverageAssessment coverage) => coverage.ServiceId == request.ServiceId
        && coverage.Environment == request.Environment && coverage.FromUtc == request.FromUtc && coverage.ToUtc == request.ToUtc
        && coverage.Sources.Count == graph.Sources.Count
        && coverage.Sources.Zip(graph.Sources).All(pair => pair.First.SnapshotId == pair.Second.SnapshotId
            && pair.First.Source == pair.Second.Source.ToString() && pair.First.Version == pair.Second.SourceVersion
            && pair.First.RecordedUtc == OperationalDependencyCoverageEvaluator.AsUtc(pair.Second.RecordedUtc));

    private static bool IsQualified(DatastoreRouteWitness witness, OperationalDependencyGraph graph,
        OperationalDependencyCoverageRequest request, string clientId, string targetId) =>
        witness.Scope == graph.Scope && witness.Source.Source == OperationalDependencySource.AzureInventory
        && witness.Source == graph.Snapshot && OperationalDependencyCoverageEvaluator.IsInWindow(witness.Source, request)
        && witness.ServiceId == request.ServiceId && witness.ClientId == clientId && witness.TargetId == targetId
        && witness.Environment.Equals(request.Environment, StringComparison.OrdinalIgnoreCase)
        && witness.FromUtc == request.FromUtc && witness.ToUtc == request.ToUtc && !string.IsNullOrWhiteSpace(witness.EvidenceId)
        && (witness.Finding == DatastoreRouteFinding.PublicOnly && witness.OtherRoutesRuledOut
            || witness.Finding == DatastoreRouteFinding.Private && witness.PrivateVerification == AzurePrivateConnectivityState.Verified);

    internal static HashSet<string> GetTracedDependents(OperationalDependencyGraph graph, string serviceId,
        string targetId, CancellationToken cancellationToken)
    {
        var incoming = (graph.TraceDependencies(serviceId, cancellationToken) ?? []).ToLookup(edge => edge.DependencyId, StringComparer.Ordinal);
        HashSet<string> visited = new(StringComparer.Ordinal) { targetId };
        Queue<string> pending = new();
        pending.Enqueue(targetId);
        while (pending.TryDequeue(out string? node))
        {
            cancellationToken.ThrowIfCancellationRequested();
            foreach (var edge in incoming[node])
            {
                if (visited.Add(edge.DependentId))
                    pending.Enqueue(edge.DependentId);
            }
        }
        visited.Remove(targetId);
        return visited;
    }

    private static string Token(OperationalAvailability state) => state.ToString().ToLowerInvariant();
}

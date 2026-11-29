using ArchLucid.Application.InfraEvidence.OperationalImpact;
using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.InfraEvidence;

using Access = ArchLucid.Core.InfraEvidence.AzureInventoryPublicNetworkAccessResolver.ObservedPublicAccess;
using ImpactNode = ArchLucid.Application.InfraEvidence.OperationalImpact.OperationalDependencyNode;

namespace ArchLucid.Application.OperationalDependencies;

/// <summary>Server-owned route evidence for one exact client-to-datastore flow and selected association.</summary>
internal sealed record OperationalDnsRouteWitness(
    OperationalDependencyScope Scope, OperationalDependencySnapshot Source, string ServiceId, string Environment,
    DateTimeOffset FromUtc, DateTimeOffset ToUtc, string LinkId, string ClientId, string DatastoreId,
    AzurePrivateConnectivityState? PrivateViaSelectedLink, AzurePrivateConnectivityState? IndependentPrivate,
    bool PublicRouteVerified, bool AllAlternativeRoutesAccountedFor, string RecordId);

public static class OperationalPrivateDnsLinkSimulation
{
    private const string Dns = "selected-dns-association";
    private const string Public = "public-datastore-ingress";
    private const int PairBudget = 32;
    private const int DatastoreBudget = 16;

    public static OperationalPrivateDnsLinkImpact? Evaluate(OperationalDependencyGraph graph,
        OperationalDependencyCoverageRequest request, OperationalDependencyCoverageAssessment coverage,
        string linkId, string? publicAccessTarget, CancellationToken ct = default) =>
        Evaluate(graph, request, coverage, linkId, publicAccessTarget, [], ct);

    internal static OperationalPrivateDnsLinkImpact? Evaluate(OperationalDependencyGraph graph,
        OperationalDependencyCoverageRequest request, OperationalDependencyCoverageAssessment coverage,
        string linkId, string? publicAccessTarget, IReadOnlyList<OperationalDnsRouteWitness> witnesses,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        if (!OperationalPublicAccessSimulation.CoverageMatches(graph, request, coverage)
            || graph.PrivateDnsLinks is not { Selected: { } link } capture || link.Id != linkId
            || capture.Source.Source != OperationalDependencySource.AzureInventory || capture.Source != graph.Snapshot
            || (publicAccessTarget is not null && (!OperationalDatastorePublicAccessCapture.IsSupportedStorageId(publicAccessTarget)
                || !graph.Nodes.Any(node => node.Id == publicAccessTarget && node.Kind == OperationalDependencyNodeKind.Data))))
            return null;

        List<string> limitations = ["association-not-named-link-or-resolver-proof", "route-model-not-service-continuity"];
        if (!OperationalDependencyCoverageEvaluator.IsInWindow(capture.Source, request))
            return Result("dns-baseline-stale", null, []);

        if (publicAccessTarget is not null && !capture.Datastores.Contains(publicAccessTarget))
            return Result("combined-target-association-unknown", null, []);

        OperationalDependencyCoverageCitation? publicEvidence = null;
        bool publicCapturedDisabled = false;
        if (publicAccessTarget is not null)
        {
            OperationalDatastorePublicAccessCapture? control = graph.DatastoreAccess?.GetValueOrDefault(publicAccessTarget);
            if (control is not null && control.State == Access.Enabled && control.Source == capture.Source)
            {
                publicEvidence = new OperationalDependencyCoverageCitation(control.Source.SnapshotId,
                    control.ResourceRowId.ToString("D"), "publicNetworkAccess", nameof(ProvenanceKind.ObservedFact), null);
            }
            else
            {
                publicCapturedDisabled = control is { State: Access.Disabled } && control.Source == capture.Source;
                limitations.Add("enabled-public-access-baseline-not-established");
            }
        }

        var stores = graph.Nodes.Where(node => node.Kind == OperationalDependencyNodeKind.Data && capture.Datastores.Contains(node.Id)
                && (publicAccessTarget is null || node.Id == publicAccessTarget))
            .Take(DatastoreBudget + 1).OrderBy(node => node.Id, StringComparer.Ordinal).ToArray();
        if (stores.Length > DatastoreBudget)
            return Result("evaluation-budget-exceeded", publicEvidence, []);

        var reachable = graph.TraceDependencies(request.ServiceId, ct) ?? [];
        var reachableIds = reachable.Select(edge => edge.DependencyId).Append(request.ServiceId).ToHashSet(StringComparer.Ordinal);
        var candidates = graph.Nodes.Where(node => reachableIds.Contains(node.Id) && (node.Kind == OperationalDependencyNodeKind.Application
                || (node.Id == request.ServiceId && node.Kind == OperationalDependencyNodeKind.Infrastructure)))
            .OrderBy(node => node.Id, StringComparer.Ordinal).ToArray();
        List<(OperationalDependencyNode Client, OperationalDependencyNode Store)> pairs = [];
        foreach (var store in stores)
        {
            var observedDependents = OperationalPublicAccessSimulation.GetTracedDependents(graph, request.ServiceId, store.Id, ct);
            foreach (var client in candidates)
            {
                if (!observedDependents.Contains(client.Id) && !capture.NetworkClients.Contains(client.Id))
                    continue;
                if (pairs.Count == PairBudget)
                    return Result("evaluation-budget-exceeded", publicEvidence, []);
                pairs.Add((client, store));
            }
        }
        if (pairs.Count == 0)
            return Result("no-candidates-not-proof-of-no-impact", publicEvidence, []);

        var model = new List<ImpactNode>
        {
            new(Dns, OperationalAvailability.Available, false, []),
            new(Public, OperationalAvailability.Available, false, []),
        };
        var rows = new (string Key, IReadOnlyList<string> Verified, IReadOnlyList<OperationalDependencyCoverageCitation> Evidence)[pairs.Count];
        for (int i = 0; i < pairs.Count; i++)
        {
            ct.ThrowIfCancellationRequested();
            var pair = pairs[i];
            var accepted = witnesses.Where(record => Qualifies(record, graph, request, capture.Source,
                linkId, pair.Client.Id, pair.Store.Id)).ToArray();
            var variants = accepted.Select(record => (record.PrivateViaSelectedLink, record.IndependentPrivate,
                record.PublicRouteVerified, record.AllAlternativeRoutesAccountedFor)).Distinct().Take(2).ToArray();
            if (variants.Length > 1 || (publicCapturedDisabled && accepted.Any(record => record.PublicRouteVerified)))
            {
                if (!limitations.Contains("conflicting-client-route-witnesses", StringComparer.Ordinal))
                    limitations.Add("conflicting-client-route-witnesses");
                variants = [];
            }
            List<string> verified = [];
            List<string> alternatives = [];
            if (variants is [var routes])
            {
                if (routes.PrivateViaSelectedLink == AzurePrivateConnectivityState.Verified)
                {
                    verified.Add("uses-selected-dns-link");
                    alternatives.Add(Dns);
                }
                if (routes.IndependentPrivate == AzurePrivateConnectivityState.Verified)
                {
                    verified.Add("verified-alternate-private-resolver");
                    string alternate = $"alternate-{i}";
                    model.Add(new ImpactNode(alternate, OperationalAvailability.Available, false, []));
                    alternatives.Add(alternate);
                }
                if (routes.PublicRouteVerified)
                {
                    verified.Add("verified-public-route");
                    alternatives.Add(Public);
                }
            }

            // A bounded set of affected routes is not a complete service graph. Include an explicit unknown
            // alternative unless trusted evidence attests that the exact flow has no unaccounted routes.
            if (variants is not [{ AllAlternativeRoutesAccountedFor: true } witness] || alternatives.Count == 0
                || IsIndeterminate(witness.PrivateViaSelectedLink) || IsIndeterminate(witness.IndependentPrivate))
            {
                string unknown = $"unknown-{i}";
                model.Add(new ImpactNode(unknown, OperationalAvailability.Unknown, false, []));
                alternatives.Add(unknown);
            }
            if (verified.Count == 0 && !limitations.Contains("one-or-more-client-routes-unknown", StringComparer.Ordinal))
                limitations.Add("one-or-more-client-routes-unknown");

            string key = $"route-{i}";
            model.Add(new ImpactNode(key, OperationalAvailability.Available, false, [alternatives]));
            rows[i] = (key, verified.AsReadOnly(), accepted.Select(record => new OperationalDependencyCoverageCitation(record.Source.SnapshotId,
                record.RecordId, "scoped-client-route-witness", nameof(ProvenanceKind.ObservedFact), null)).Distinct().ToArray());
        }

        // These nodes describe one connection only. Unknown alternatives cover non-exhaustive route evidence.
        // TopologyComplete applies to this synthetic circuit, never the workload or captured topology.
        OperationalImpactAssessment dnsOnly = Assess([Dns]);
        OperationalImpactAssessment? publicOnly = publicEvidence is null ? null : Assess([Public]);
        OperationalImpactAssessment? both = publicEvidence is null ? null : Assess([Dns, Public]);
        var impacts = pairs.Select((pair, i) => new OperationalPrivateDnsClientImpact(pair.Client.Id, pair.Client.Label,
            pair.Store.Id, pair.Store.Label, rows[i].Verified, Token(dnsOnly.Services[rows[i].Key]),
            publicOnly is null ? null : Token(publicOnly.Services[rows[i].Key]),
            both is null ? null : Token(both.Services[rows[i].Key]), rows[i].Evidence)).ToArray();
        ct.ThrowIfCancellationRequested();
        return Result(publicAccessTarget is not null && both is null ? "dns-only-combination-not-evaluated" : "modeled", publicEvidence, impacts);

        OperationalImpactAssessment Assess(IReadOnlyList<string> removed) =>
            OperationalImpactEvaluator.Assess(new OperationalScenario(model, removed, TopologyComplete: true));
        OperationalPrivateDnsLinkImpact Result(string status, OperationalDependencyCoverageCitation? control,
            IReadOnlyList<OperationalPrivateDnsClientImpact> clients) =>
            new(status, link, publicAccessTarget, control, limitations.AsReadOnly(), clients);
    }

    private static bool IsIndeterminate(AzurePrivateConnectivityState? value) =>
        value is not (null or AzurePrivateConnectivityState.Verified or AzurePrivateConnectivityState.Blocked);

    private static string Token(OperationalAvailability state) => state switch
    {
        OperationalAvailability.Available => "verified-route-retained-in-model",
        OperationalAvailability.Unavailable => "all-evidenced-routes-lost-in-model",
        _ => "unknown",
    };

    private static bool Qualifies(OperationalDnsRouteWitness record, OperationalDependencyGraph graph,
        OperationalDependencyCoverageRequest request, OperationalDependencySnapshot source, string linkId, string clientId, string storeId) =>
        record.Scope == graph.Scope && record.Source == source && record.ServiceId == request.ServiceId
        && record.Environment.Equals(request.Environment, StringComparison.OrdinalIgnoreCase) && record.FromUtc == request.FromUtc
        && record.ToUtc == request.ToUtc && record.LinkId == linkId && record.ClientId == clientId && record.DatastoreId == storeId
        && !string.IsNullOrWhiteSpace(record.RecordId);
}

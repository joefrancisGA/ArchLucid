using ArchLucid.Application.OperationalDependencies;
using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.InfraEvidence;

using Access = ArchLucid.Core.InfraEvidence.AzureInventoryPublicNetworkAccessResolver.ObservedPublicAccess;

namespace ArchLucid.Application.Tests.OperationalDependencies;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class OperationalPublicAccessSimulationTests
{
    private const string Root = "graph:checkout";
    private const string Public = "graph:public-client";
    private const string Private = "graph:private-client";
    private const string Unknown = "graph:unknown-client";
    private const string Store = "arm:/subscriptions/sub/resourcegroups/rg/providers/microsoft.storage/storageaccounts/orders";
    private static readonly DateTimeOffset From = new(2026, 11, 25, 0, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset To = From.AddDays(2);

    [Fact]
    public void Public_only_verified_private_and_unknown_clients_get_distinct_outcomes_without_global_safe_claim()
    {
        OperationalDependencyGraph graph = Graph();
        var result = Preview(graph, [PublicWitness(graph), PrivateWitness(graph)]);
        Assert.Equal("modeled", result.Status);
        Assert.Equal("enabled", result.RecordedPublicAccess);
        Assert.False(result.TopologyComplete);
        Assert.Equal("publicNetworkAccess", result.BaselineEvidence!.NativeRelationship);
        Assert.Equal(graph.Snapshot.SnapshotId, result.BaselineEvidence.SnapshotId);
        Assert.Equal(1, result.MinimumModeledCriticalClientOutages);
        Assert.Equal(3, result.MaximumModeledCriticalClientOutages);
        Assert.Contains(result.Clients, client => client.ClientId == Public && client.PathClassification == "public-only"
            && client.ModeledAvailabilityBefore == "unknown" && client.ModeledAvailabilityAfter == "unavailable");
        Assert.Contains(result.Clients, client => client.ClientId == Private && client.PathClassification == "verified-private"
            && client.ModeledAvailabilityAfter == "unknown" && client.Evidence.Single().RecordId == "trusted-private-route");
        Assert.Contains(result.Clients, client => client.ClientId == Unknown && client.PathClassification == "unknown"
            && client.ModeledAvailabilityAfter == "unknown" && client.Evidence.Count == 0);
        Assert.Equal(Access.Enabled, graph.DatastoreAccess![Store].State);
    }

    [Fact]
    public void Configuration_and_generic_observed_dependency_cannot_verify_either_client_route()
    {
        var result = Preview(Graph());
        Assert.NotEmpty(result.Clients);
        Assert.All(result.Clients, client =>
        {
            Assert.Equal("unknown", client.PathClassification);
            Assert.Equal("unknown", client.ModeledAvailabilityAfter);
        });
        Assert.Equal(0, result.MinimumModeledCriticalClientOutages);
        Assert.Equal(3, result.MaximumModeledCriticalClientOutages);
        Assert.Contains("one-or-more-client-routes-unknown", result.Limitations);
    }

    [Theory]
    [InlineData("foreign-tenant")]
    [InlineData("foreign-workspace")]
    [InlineData("foreign-project")]
    [InlineData("wrong-snapshot")]
    [InlineData("wrong-version")]
    [InlineData("wrong-client")]
    [InlineData("wrong-target")]
    [InlineData("wrong-environment")]
    [InlineData("wrong-window")]
    [InlineData("no-record")]
    [InlineData("not-public-only")]
    [InlineData("private-configuration-only")]
    public void Unqualified_or_wrong_scope_route_receipts_do_not_upgrade_a_client(string error)
    {
        var graph = Graph();
        var witness = PublicWitness(graph);
        witness = error switch
        {
            "foreign-tenant" => witness with { Scope = graph.Scope with { TenantId = Guid.NewGuid() } },
            "foreign-workspace" => witness with { Scope = graph.Scope with { WorkspaceId = Guid.NewGuid() } },
            "foreign-project" => witness with { Scope = graph.Scope with { ProjectId = Guid.NewGuid() } },
            "wrong-snapshot" => witness with { Source = graph.Snapshot with { SnapshotId = Guid.NewGuid() } },
            "wrong-version" => witness with { Source = graph.Snapshot with { SourceVersion = "older" } },
            "wrong-client" => witness with { ClientId = "missing" },
            "wrong-target" => witness with { TargetId = Store + "-different" },
            "wrong-environment" => witness with { Environment = "staging" },
            "wrong-window" => witness with { ToUtc = To.AddMinutes(-1) },
            "no-record" => witness with { EvidenceId = " " },
            "not-public-only" => witness with { OtherRoutesRuledOut = false },
            _ => PrivateWitness(graph) with { PrivateVerification = AzurePrivateConnectivityState.ConfigurationSupported },
        };
        var result = Preview(graph, [witness]);
        Assert.All(result.Clients, row => Assert.Equal("unknown", row.PathClassification));
        Assert.Equal(0, result.MinimumModeledCriticalClientOutages);
    }

    [Fact]
    public void Conflicting_route_receipts_are_visible_as_unknown_not_overwritten()
    {
        var graph = Graph();
        var result = Preview(graph, [PublicWitness(graph), PrivateWitness(graph) with { ClientId = Public }]);
        var client = Assert.Single(result.Clients, client => client.ClientId == Public);
        Assert.Equal("unknown", client.PathClassification);
        Assert.Equal(2, client.Evidence.Count);
        Assert.Contains("conflicting-client-route-evidence", result.Limitations);
    }

    [Fact]
    public void Missing_stale_or_already_disabled_baseline_does_not_return_a_safety_or_outage_estimate()
    {
        var missing = Preview(Graph(Access.Unknown));
        var stale = Preview(Graph(observedUtc: From.AddDays(-1)));
        var disabled = Preview(Graph(Access.Disabled));
        Assert.Equal("insufficient-baseline-evidence", missing.Status);
        Assert.Equal("insufficient-baseline-evidence", stale.Status);
        Assert.Equal("already-disabled", disabled.Status);

        foreach (var item in new[] { missing, stale, disabled })
        {
            Assert.Null(item.MinimumModeledCriticalClientOutages);
            Assert.Null(item.MaximumModeledCriticalClientOutages);
            Assert.False(item.TopologyComplete);
        }
    }

    [Fact]
    public void Disconnected_or_oversized_graph_never_turns_omitted_clients_into_no_impact()
    {
        var disconnected = Preview(Graph(clients: []));
        Assert.Equal("insufficient-dependency-evidence", disconnected.Status);
        Assert.Null(disconnected.MinimumModeledCriticalClientOutages);
        var large = Preview(Graph(clients: Enumerable.Range(0, 61).Select(i => $"graph:c{i}").ToArray()));
        Assert.Equal("budget-exceeded", large.Status);
        Assert.Null(large.MaximumModeledCriticalClientOutages);
        Assert.False(large.TopologyComplete);
    }

    [Fact]
    public void Coverage_from_a_different_source_version_and_unsupported_datastore_are_rejected()
    {
        var graph = Graph();
        var request = Request();
        var assessment = OperationalDependencyCoverageEvaluator.Evaluate(graph, request)!.Assessment!;
        Assert.Null(OperationalPublicAccessSimulation.Evaluate(graph, request, assessment with
        {
            Sources = [assessment.Sources[0] with { Version = "not-current" }],
        }, Store));
        Assert.Null(OperationalPublicAccessSimulation.Evaluate(graph, request, assessment, Store + "/blobServices/default"));
        Assert.Null(OperationalPublicAccessSimulation.Evaluate(graph, request, assessment, Store + "-not-in-graph"));
    }

    [Theory]
    [InlineData(false, false, Access.Enabled)]
    [InlineData(true, false, Access.Unknown)]
    [InlineData(false, true, Access.Unknown)]
    public void Inventory_projection_only_extracts_an_explicit_unredacted_uncontradicted_setting(
        bool redacted, bool conflict, Access expected)
    {
        var scope = new OperationalDependencyScope(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        Guid snapshotId = Guid.NewGuid();
        Guid rowId = Guid.NewGuid();
        List<AzureInventoryResourcePropertyReadModel> raw =
            [new() { ResourceRowId = rowId, PropertyKey = "publicNetworkAccess", PropertyValue = "Enabled", IsRedacted = redacted }];

        if (conflict)
            raw.Add(new() { ResourceRowId = rowId, PropertyKey = "properties.publicNetworkAccess", PropertyValue = "Disabled" });

        var snapshot = new AzureInventorySnapshotDetailReadModel
        {
            Header = new AzureInventorySnapshotRecord { SnapshotId = snapshotId, TenantId = scope.TenantId, WorkspaceId = scope.WorkspaceId,
                ProjectId = scope.ProjectId, CapturedUtc = From.UtcDateTime, CaptureStatus = AzureInventoryCaptureStatus.Succeeded },
            Resources = [new AzureInventoryResourceRecord { SnapshotId = snapshotId, TenantId = scope.TenantId, ResourceRowId = rowId,
                AzureResourceId = Store[4..], ResourceType = "Microsoft.Storage/storageAccounts" }],
            Properties = raw,
        };
        var withoutPreview = OperationalDependencyProjection.FromInventory(scope, snapshot, CancellationToken.None)!;
        Assert.Null(withoutPreview.DatastoreAccess);
        var withPreview = OperationalDependencyProjection.FromInventory(scope, snapshot, CancellationToken.None, Store)!;
        Assert.Equal(expected, withPreview.DatastoreAccess?.GetValueOrDefault(Store)?.State ?? Access.Unknown);
        Assert.Equal("Enabled", raw[0].PropertyValue);
    }

    private static OperationalDependencyGraph Graph(Access state = Access.Enabled, DateTimeOffset? observedUtc = null, string[]? clients = null)
    {
        clients ??= [Public, Private, Unknown];
        var scope = new OperationalDependencyScope(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var pin = new OperationalDependencySnapshot(OperationalDependencySource.AzureInventory, Guid.NewGuid(), "capture-v1",
            (observedUtc ?? From.AddHours(1)).UtcDateTime);
        const string privateEndpoint = "graph:private-endpoint";
        var nodes = new[] { Node(Root, OperationalDependencyNodeKind.BusinessService), Node(Store, OperationalDependencyNodeKind.Data),
            Node(privateEndpoint, OperationalDependencyNodeKind.Network) }.Concat(clients.Select(id => Node(id, OperationalDependencyNodeKind.Application)));
        var edges = clients.SelectMany(id => new[] { Edge(Root, id, OperationalDependencyKind.Service),
            Edge(id, Store, OperationalDependencyKind.Data), Edge(id, privateEndpoint, OperationalDependencyKind.NetworkAttachment) })
            .Append(Edge(privateEndpoint, Store, OperationalDependencyKind.PrivateEndpointTarget));
        var controls = state == Access.Unknown ? null : new Dictionary<string, OperationalDatastorePublicAccessCapture>
            { [Store] = new(pin, Guid.NewGuid(), state) };
        return new OperationalDependencyGraph(scope, pin, nodes, edges, datastoreAccess: controls);

        OperationalDependencyEdge Edge(string from, string to, OperationalDependencyKind kind) => new(from, to, kind,
            new OperationalDependencySemantics(), new OperationalDependencyEvidence(pin, $"{from}/{to}", "inventory-typed-edge", ProvenanceKind.ObservedFact, null));
        static OperationalDependencyNode Node(string id, OperationalDependencyNodeKind kind) => new(id, id, kind,
            kind == OperationalDependencyNodeKind.Application ? OperationalDependencyCriticality.Critical : OperationalDependencyCriticality.Unspecified);
    }

    private static DatastoreRouteWitness PublicWitness(OperationalDependencyGraph graph) => new(graph.Scope, graph.Snapshot,
        Root, Public, Store, "production", From, To, DatastoreRouteFinding.PublicOnly, "trusted-public-only-route", true);
    private static DatastoreRouteWitness PrivateWitness(OperationalDependencyGraph graph) => new(graph.Scope, graph.Snapshot,
        Root, Private, Store, "production", From, To, DatastoreRouteFinding.Private, "trusted-private-route", false, AzurePrivateConnectivityState.Verified);
    private static OperationalDependencyCoverageRequest Request() => OperationalDependencyCoverageRequest.TryCreate(Root, "production", From, To, null)!;
    private static OperationalPublicAccessImpact Preview(OperationalDependencyGraph graph, DatastoreRouteWitness[]? witnesses = null)
    {
        var request = Request();
        return OperationalPublicAccessSimulation.Evaluate(graph, request,
            OperationalDependencyCoverageEvaluator.Evaluate(graph, request)!.Assessment!, Store, witnesses ?? [])!;
    }
}

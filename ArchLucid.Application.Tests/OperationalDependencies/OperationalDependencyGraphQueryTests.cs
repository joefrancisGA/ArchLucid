using ArchLucid.Application.OperationalDependencies;
using ArchLucid.Contracts.Persistence.Graph;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Persistence.Ports;
using ArchLucid.Core.Scoping;
using ArchLucid.KnowledgeGraph;
using ArchLucid.Persistence.InfraEvidence;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Models;

using Moq;

namespace ArchLucid.Application.Tests.OperationalDependencies;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class OperationalDependencyGraphQueryTests
{
    private const string ArmPrefix = "/subscriptions/sub/resourceGroups/shared/providers/";
    private const string App = ArmPrefix + "Microsoft.Web/sites/orders";
    private const string Endpoint = ArmPrefix + "Microsoft.Network/privateEndpoints/orders";
    private const string Dns = ArmPrefix + "Microsoft.Network/privateDnsZones/orders.local";
    private const string Store = ArmPrefix + "Microsoft.Storage/storageAccounts/orders";

    [Fact]
    public async Task Both_product_reads_keep_same_native_directions_and_separate_provenance()
    {
        Fixture f = new();
        GraphSnapshot arch = f.Graph(
            [Node("orders", App, "Microsoft.Web/sites"), Node("pe", Endpoint, "Microsoft.Network/privateEndpoints"),
             Node("dns", Dns, "Microsoft.Network/privateDnsZones"), Node("storage", Store, "Microsoft.Storage/storageAccounts")],
            [Edge("graph-dep", "orders", "pe", GraphEdgeTypes.DependsOn),
             Edge("graph-dns", "pe", "dns", "peDnsZoneGroup"),
             Edge("graph-data", "pe", "storage", "privateEndpointTarget")]);
        arch.Edges[1].Properties["structuredDiagram.provenanceKind"] = "ObservedFact";
        f.ReturnArchitecture(arch);
        f.ReturnInventory(f.Inventory(
            [Relation(App.ToUpperInvariant() + "/", Endpoint, "CONNECTS_TO", "inventory-observed-dependency"),
             Relation(Endpoint, Dns, "peDnsZoneGroup"), Relation(Endpoint, Store, "privateEndpointTarget")]));

        OperationalDependencyGraph architecture = Assert.IsType<OperationalDependencyGraph>(
            await f.Query.ReadForArchitectureRunAsync(f.Scope, f.RunId));
        OperationalDependencyGraph secureNow = Assert.IsType<OperationalDependencyGraph>(
            await f.Query.ReadForSecureNowInventoryAsync(f.Scope, f.InventoryId));
        (string From, string To, OperationalDependencyKind Kind)[] expected =
        [
            (Arm(App), Arm(Endpoint), OperationalDependencyKind.Service),
            (Arm(Endpoint), Arm(Dns), OperationalDependencyKind.DnsConfiguration),
            (Arm(Endpoint), Arm(Store), OperationalDependencyKind.PrivateEndpointTarget),
        ];
        Assert.Equal(expected, Shape(architecture.TraceDependencies(Arm(App))!));
        Assert.Equal(expected, Shape(secureNow.TraceDependencies(Arm(App))!));
        Assert.Equal(1, architecture.SchemaVersion);
        Assert.Equal(new OperationalDependencyScope(f.Scope.TenantId, f.Scope.WorkspaceId, f.Scope.ProjectId), secureNow.Scope);
        Assert.Equal(new OperationalDependencySnapshot(OperationalDependencySource.ArchitectureGraph,
            arch.GraphSnapshotId, "1", arch.CreatedUtc), architecture.Snapshot);
        Assert.Equal(new OperationalDependencySnapshot(OperationalDependencySource.AzureInventory,
            f.InventoryId, "capture-v7", f.Recorded), secureNow.Snapshot);
        Assert.Equal("graph-dns", architecture.Edges.Single(e => e.Kind == OperationalDependencyKind.DnsConfiguration).Evidence.RecordKey);
        Assert.Null(architecture.Edges.Single(e => e.Kind == OperationalDependencyKind.DnsConfiguration).Evidence.Provenance);
        Assert.All(secureNow.Edges, e => Assert.Equal(ProvenanceKind.ObservedFact, e.Evidence.Provenance));
        Assert.Equal("inventory-observed-dependency", secureNow.Edges.Single(e => e.Kind == OperationalDependencyKind.Service).Evidence.SourceRule);
        Assert.All(architecture.Edges, edge => Assert.Equal(architecture.Snapshot, edge.Evidence.Source));
        Assert.All(secureNow.Edges, edge => Assert.Equal(secureNow.Snapshot, edge.Evidence.Source));
        Assert.All(secureNow.Edges, e => Assert.Equal(OperationalDependencyRequirement.Unspecified, e.Semantics.Requirement));
        Assert.Empty(secureNow.TraceDependencies(Arm(Store))!);
        Assert.Null(secureNow.TraceDependencies("not-in-the-capture"));
    }

    [Fact]
    public async Task Traces_shared_services_and_cycles_with_declared_conditions_and_alternative_roles()
    {
        Fixture f = new();
        GraphNode business = Node("checkout");
        business.Properties["operational.kind"] = "BusinessService";
        business.Properties["operational.criticality"] = "Critical";
        GraphEdge needed = Edge("service-app", "checkout", "app");
        needed.Properties["operational.requirement"] = "Required";
        GraphEdge primary = Edge("app-primary", "app", "primary");
        primary.Properties["operational.requirement"] = "Required";
        primary.Properties["operational.alternativeRole"] = "Primary";
        primary.Properties["operational.alternativeGroup"] = "orders-data";
        GraphEdge standby = Edge("app-standby", "app", "standby");
        standby.Properties["operational.requirement"] = "Conditional";
        standby.Properties["operational.activationCondition"] = "primary service unavailable";
        standby.Properties["operational.alternativeRole"] = "Standby";
        standby.Properties["operational.alternativeGroup"] = "orders-data";
        GraphEdge redundant = Edge("app-optional", "app", "mirror");
        redundant.Properties["operational.alternativeRole"] = "Redundant";
        redundant.Properties["operational.alternativeGroup"] = "reporting";
        GraphEdge unrelated = Edge("network-only", "checkout", "standby", GraphEdgeTypes.ConnectsTo);
        f.ReturnArchitecture(f.Graph(
            [business, Node("app"), Node("primary"), Node("standby"), Node("mirror"), Node("billing")],
            [unrelated, redundant, standby, needed, primary, Edge("cycle", "primary", "app"), Edge("billing-app", "billing", "app")]));

        OperationalDependencyGraph graph = (await f.Query.ReadForArchitectureRunAsync(f.Scope, f.RunId))!;
        Assert.Equal(OperationalDependencyNodeKind.BusinessService, graph.Nodes.Single(n => n.Id == "graph:checkout").Kind);
        Assert.Equal(OperationalDependencyCriticality.Critical, graph.Nodes.Single(n => n.Id == "graph:checkout").Criticality);
        IReadOnlyList<OperationalDependencyEdge> trace = graph.TraceDependencies("graph:checkout")!;
        Assert.Equal(new[] { "service-app", "app-optional", "app-primary", "app-standby", "cycle" },
            trace.Select(x => x.Evidence.RecordKey));
        Assert.Equal(new OperationalDependencySemantics(OperationalDependencyRequirement.Required,
            Alternative: OperationalDependencyAlternative.Primary, AlternativeGroup: "orders-data"), trace[2].Semantics);
        Assert.Equal(new OperationalDependencySemantics(OperationalDependencyRequirement.Conditional, "primary service unavailable",
            OperationalDependencyAlternative.Standby, "orders-data"), trace[3].Semantics);
        Assert.Equal(OperationalDependencyAlternative.Redundant, trace[1].Semantics.Alternative);
        Assert.Equal("graph:app", graph.TraceDependencies("graph:billing")![0].DependencyId);
        Assert.DoesNotContain(trace, e => e.DependentId == "graph:checkout" && e.DependencyId == "graph:standby");
    }

    [Fact]
    public async Task Existing_typed_relationships_remain_distinct_from_generic_service_dependencies()
    {
        Fixture f = new();
        GraphNode identity = Node("identity", ArmPrefix + "Microsoft.ManagedIdentity/userAssignedIdentities/orders",
            "Microsoft.ManagedIdentity/userAssignedIdentities");
        GraphNode external = Node("external");
        external.Properties["operational.kind"] = "ExternalIntegration";
        GraphSnapshot graph = f.Graph([Node("orders"), identity, external, Node("network"), Node("db")],
        [
            Edge("identity-binding", "orders", "identity", GraphEdgeTypes.UsesIdentity),
            Edge("app-subnet", "orders", "network", "appServiceToSubnet"),
            Edge("linked-data", "orders", "db", "adfLinkedService"),
            Edge("external-connector", "orders", "external", "serviceConnectorLink"),
            Edge("possible-rights", "identity", "db", GraphEdgeTypes.MayAccess),
        ]);
        f.ReturnArchitecture(graph);
        OperationalDependencyGraph result = (await f.Query.ReadForArchitectureRunAsync(f.Scope, f.RunId))!;
        Assert.Equal(OperationalDependencyNodeKind.Identity, result.Nodes.Single(n => n.Label == "identity").Kind);
        Assert.Equal(OperationalDependencyNodeKind.ExternalIntegration, result.Nodes.Single(n => n.Label == "external").Kind);
        Assert.Equal(new[] { OperationalDependencyKind.NetworkAttachment, OperationalDependencyKind.Identity,
                OperationalDependencyKind.Data, OperationalDependencyKind.ExternalIntegration }.Order(),
            result.Edges.Select(e => e.Kind).Order());
        Assert.DoesNotContain(result.Edges, e => e.Evidence.RecordKey == "possible-rights");
    }

    [Fact]
    public async Task SecureNow_can_join_a_pinned_business_service_declaration_without_losing_source_identity()
    {
        Fixture f = new();
        GraphNode business = Node("orders-business");
        business.Properties["operational.kind"] = "BusinessService";
        business.Properties["operational.criticality"] = "Critical";
        GraphEdge required = Edge("orders-app", "orders-business", "orders");
        required.Properties["operational.requirement"] = "Required";
        GraphEdge fallback = Edge("orders-fallback", "orders-business", "fallback");
        fallback.Properties["operational.requirement"] = "Conditional";
        fallback.Properties["operational.activationCondition"] = "main application unavailable";
        fallback.Properties["operational.alternativeRole"] = "Standby";
        fallback.Properties["operational.alternativeGroup"] = "orders-front-end";
        GraphSnapshot declarations = f.Graph(
            [business, Node("orders", App, "Microsoft.Web/sites"), Node("fallback"), Node("old-overlay")],
            [required, fallback, Edge("prior-inventory-relation", "orders", "old-overlay", "peDnsZoneGroup")]);
        f.ReturnArchitecture(declarations);
        f.ReturnInventory(f.Inventory([Relation(App, Endpoint, "observedDependency"), Relation(Endpoint, Store, "privateEndpointTarget")]));

        OperationalDependencyGraph joint = Assert.IsType<OperationalDependencyGraph>(
            await f.Query.ReadForSecureNowInventoryAsync(f.Scope, f.InventoryId,
                new OperationalArchitectureEvidencePin(f.RunId, declarations.GraphSnapshotId)));
        Assert.Equal(new[] { f.InventoryId, declarations.GraphSnapshotId }, joint.Sources.Select(x => x.SnapshotId));
        IReadOnlyList<OperationalDependencyEdge> path = joint.TraceDependencies("graph:orders-business")!;
        Assert.Equal(4, path.Count);
        Assert.Contains(path, edge => edge.DependencyId == Arm(Store) && edge.Evidence.Source.SnapshotId == f.InventoryId);
        Assert.Contains(path, edge => edge.DependencyId == Arm(App) && edge.Semantics.Requirement == OperationalDependencyRequirement.Required
            && edge.Evidence.Source.SnapshotId == declarations.GraphSnapshotId);
        Assert.Contains(path, edge => edge.Semantics.Alternative == OperationalDependencyAlternative.Standby
            && edge.Evidence.RecordKey == "orders-fallback");
        Assert.DoesNotContain(joint.Nodes, node => node.Id == "graph:old-overlay");
    }

    [Fact]
    public async Task Stale_declaration_pin_never_reads_or_falls_back_to_a_different_snapshot()
    {
        Fixture f = new();
        f.ReturnArchitecture(f.Graph([], []));
        Assert.Null(await f.Query.ReadForSecureNowInventoryAsync(f.Scope, f.InventoryId,
            new OperationalArchitectureEvidencePin(f.RunId, Guid.NewGuid())));
        f.Graphs.VerifyNoOtherCalls();
        f.InventoryRepo.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Unsupported_invented_or_unpinned_evidence_does_not_create_dependencies_or_failover()
    {
        Fixture f = new();
        GraphEdge heuristic = Edge("inferred", "orders", "dns");
        heuristic.ProvenanceKind = "DeterministicInference";
        heuristic.Properties["operational.requirement"] = "Required";
        GraphEdge malformed = Edge("malformed", "orders", "storage");
        malformed.Properties["operational.requirement"] = "Conditional";
        malformed.Properties["operational.alternativeRole"] = "Standby";
        GraphEdge numeric = Edge("numeric", "orders", "pe");
        numeric.Properties["operational.requirement"] = "1";
        f.ReturnArchitecture(f.Graph(
            [Node("orders"), Node("pe"), Node("dns"), Node("storage")],
            [heuristic, malformed, numeric, Edge("permission", "orders", "storage", GraphEdgeTypes.CanRead),
             Edge("absent", "orders", "outside-scope")]));
        f.ReturnInventory(f.Inventory(
            [Relation(App, Store, "CONNECTS_TO", "generic-adjacency"),
             Relation(App, Store, "MAY_ACCESS", "inventory-observed-dependency"),
             Relation(App, Store, "observedDependency", provenance: ProvenanceKind.HumanAssertion, declaration: Guid.NewGuid()),
             Relation(App, ArmPrefix + "Microsoft.Storage/storageAccounts/not-captured", "observedDependency")]));

        OperationalDependencyGraph arch = (await f.Query.ReadForArchitectureRunAsync(f.Scope, f.RunId))!;
        OperationalDependencyGraph inv = (await f.Query.ReadForSecureNowInventoryAsync(f.Scope, f.InventoryId))!;
        Assert.Equal(3, arch.Edges.Count);
        Assert.All(arch.Edges, edge => Assert.Equal(new OperationalDependencySemantics(), edge.Semantics));
        Assert.Empty(inv.Edges);
    }

    [Theory]
    [InlineData("tenant")]
    [InlineData("workspace")]
    [InlineData("project")]
    public async Task Both_readers_fail_closed_if_persistence_returns_sibling_scope(string dimension)
    {
        Fixture f = new();
        ScopeContext foreign = new() { TenantId = f.Scope.TenantId, WorkspaceId = f.Scope.WorkspaceId, ProjectId = f.Scope.ProjectId };
        switch (dimension)
        {
            case "tenant": foreign.TenantId = Guid.NewGuid(); break;
            case "workspace": foreign.WorkspaceId = Guid.NewGuid(); break;
            default: foreign.ProjectId = Guid.NewGuid(); break;
        }

        f.ReturnArchitecture(f.Graph([], []), foreign);
        f.ReturnInventory(f.Inventory([Relation(App, Store, "observedDependency")], foreign));
        Assert.Null(await f.Query.ReadForArchitectureRunAsync(f.Scope, f.RunId));
        Assert.Null(await f.Query.ReadForSecureNowInventoryAsync(f.Scope, f.InventoryId));
        f.Graphs.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Rejects_wrong_graph_anchors_and_out_of_scope_resource_rows()
    {
        Fixture f = new();
        f.ReturnArchitecture(f.Graph([], [], contextId: Guid.NewGuid()));
        f.ReturnInventory(f.Inventory([Relation(App, Store, "observedDependency")], resourceSnapshot: Guid.NewGuid()));
        Assert.Null(await f.Query.ReadForArchitectureRunAsync(f.Scope, f.RunId));
        Assert.Null(await f.Query.ReadForSecureNowInventoryAsync(f.Scope, f.InventoryId));
    }

    [Theory]
    [InlineData(AzureInventoryCaptureStatus.Pending)]
    [InlineData(AzureInventoryCaptureStatus.Failed)]
    public async Task Incomplete_materialization_is_not_an_empty_dependency_graph(AzureInventoryCaptureStatus status)
    {
        Fixture f = new();
        f.ReturnInventory(f.Inventory([], status: status));
        Assert.Null(await f.Query.ReadForSecureNowInventoryAsync(f.Scope, f.InventoryId));
    }

    [Fact]
    public async Task Insufficient_scope_does_not_query_any_repository_and_cancellation_is_propagated()
    {
        Fixture f = new();
        ScopeContext invalid = new() { TenantId = f.Scope.TenantId };
        Assert.Null(await f.Query.ReadForArchitectureRunAsync(invalid, f.RunId));
        Assert.Null(await f.Query.ReadForSecureNowInventoryAsync(invalid, f.InventoryId));
        CancellationToken cancelled = new(canceled: true);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => f.Query.ReadForArchitectureRunAsync(f.Scope, f.RunId, cancelled));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => f.Query.ReadForSecureNowInventoryAsync(f.Scope, f.InventoryId, cancelled));
        f.Runs.VerifyNoOtherCalls();
        f.Graphs.VerifyNoOtherCalls();
        f.InventoryRepo.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Deterministic_snapshot_preserves_distinct_citations_and_does_not_mutate_source()
    {
        Fixture f = new();
        GraphEdge a = Edge("first", "src", "dst");
        GraphEdge b = Edge("second", "src", "dst");
        GraphSnapshot original = f.Graph([Node("src"), Node("dst")],
            [b, a, a, Edge("collision", "src", "dst"), Edge("collision", "dst", "src")]);
        f.ReturnArchitecture(original);
        OperationalDependencyGraph first = (await f.Query.ReadForArchitectureRunAsync(f.Scope, f.RunId))!;
        Assert.Equal(new[] { "second", "first", "first", "collision", "collision" }, original.Edges.Select(e => e.EdgeId));
        original.Nodes.Reverse();
        original.Edges.Reverse();
        OperationalDependencyGraph second = (await f.Query.ReadForArchitectureRunAsync(f.Scope, f.RunId))!;
        Assert.Equal(first.Nodes, second.Nodes);
        Assert.Equal(first.Edges, second.Edges);
        Assert.Equal(new[] { "first", "second" }, first.Edges.Select(e => e.Evidence.RecordKey));
        original.Nodes.Clear();
        Assert.Equal(2, first.Nodes.Count);
    }

    private static string Arm(string id) => "arm:" + id.ToLowerInvariant();

    private static IEnumerable<(string From, string To, OperationalDependencyKind Kind)> Shape(
        IEnumerable<OperationalDependencyEdge> edges) => edges.Select(e => (e.DependentId, e.DependencyId, e.Kind));

    private static GraphNode Node(string id, string? arm = null, string? type = null)
    {
        GraphNode node = new() { NodeId = id, NodeType = GraphNodeTypes.TopologyResource, Label = id };

        if (arm is not null)
            node.Properties["arm.id"] = arm;

        if (type is not null)
            node.Properties["arm.type"] = type;
        return node;
    }

    private static GraphEdge Edge(string id, string from, string to, string type = GraphEdgeTypes.DependsOn) => new()
    {
        EdgeId = id, FromNodeId = from, ToNodeId = to, EdgeType = type,
        ProvenanceKind = StringComparer.Ordinal.Equals(type, GraphEdgeTypes.DependsOn) ? "HumanAssertion" : null,
    };

    private static AzureInventoryResourceRelationshipReadModel Relation(
        string from, string to, string type, string? rule = null,
        ProvenanceKind provenance = ProvenanceKind.ObservedFact, Guid? declaration = null) => new()
    {
        FromAzureResourceId = from, ToAzureResourceId = to, RelationshipType = type, InferenceSource = rule,
        ProvenanceKind = provenance, DeclaredConnectionId = declaration,
    };

    private sealed class Fixture
    {
        public readonly ScopeContext Scope = new() { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() };
        public readonly Guid RunId = Guid.NewGuid();
        public readonly Guid InventoryId = Guid.NewGuid();
        public readonly DateTime Recorded = new(2026, 11, 29, 15, 0, 0, DateTimeKind.Utc);
        private readonly Guid _graphId = Guid.NewGuid();
        private readonly Guid _contextId = Guid.NewGuid();
        public readonly Mock<IRunRepository> Runs = new(MockBehavior.Strict);
        public readonly Mock<IGraphSnapshotRepository> Graphs = new(MockBehavior.Strict);
        public readonly Mock<IAzureInventorySnapshotRepository> InventoryRepo = new(MockBehavior.Strict);
        public OperationalDependencyGraphQuery Query => new(Runs.Object, Graphs.Object, InventoryRepo.Object);

        public GraphSnapshot Graph(List<GraphNode> nodes, List<GraphEdge> edges, Guid? contextId = null) => new()
        {
            GraphSnapshotId = _graphId, ContextSnapshotId = contextId ?? _contextId,
            RunId = RunId, CreatedUtc = Recorded, Nodes = nodes, Edges = edges,
        };

        public AzureInventorySnapshotDetailReadModel Inventory(
            IReadOnlyList<AzureInventoryResourceRelationshipReadModel> relations, ScopeContext? snapshotScope = null,
            Guid? resourceSnapshot = null, AzureInventoryCaptureStatus status = AzureInventoryCaptureStatus.Partial)
        {
            ScopeContext actual = snapshotScope ?? Scope;
            return new AzureInventorySnapshotDetailReadModel
            {
                Header = new AzureInventorySnapshotRecord
                {
                    SnapshotId = InventoryId, TenantId = actual.TenantId, WorkspaceId = actual.WorkspaceId, ProjectId = actual.ProjectId,
                    CaptureVersion = "capture-v7", CapturedUtc = Recorded, CaptureStatus = status,
                },
                Resources =
                [
                    Resource(App, "Microsoft.Web/sites"), Resource(Endpoint, "Microsoft.Network/privateEndpoints"),
                    Resource(Dns, "Microsoft.Network/privateDnsZones"), Resource(Store, "Microsoft.Storage/storageAccounts"),
                ],
                Relationships = relations,
            };

            AzureInventoryResourceRecord Resource(string id, string type) => new()
            {
                SnapshotId = resourceSnapshot ?? InventoryId, TenantId = actual.TenantId, AzureResourceId = id, ResourceType = type,
            };
        }

        public void ReturnArchitecture(GraphSnapshot snapshot, ScopeContext? runScope = null)
        {
            ScopeContext actual = runScope ?? Scope;
            Runs.Setup(r => r.GetByIdAsync(It.Is<ScopeContext>(s => SameScope(s)), RunId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new RunRecord
                {
                    RunId = RunId, TenantId = actual.TenantId, WorkspaceId = actual.WorkspaceId, ScopeProjectId = actual.ProjectId,
                    GraphSnapshotId = _graphId, ContextSnapshotId = _contextId,
                });
            Graphs.Setup(r => r.GetByIdAsync(It.Is<ScopeContext>(s => SameScope(s)), _graphId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(snapshot);
        }

        public void ReturnInventory(AzureInventorySnapshotDetailReadModel snapshot) => InventoryRepo
            .Setup(r => r.TryGetCanonicalSnapshotDetailAsync(It.Is<ScopeContext>(s => SameScope(s)), InventoryId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(snapshot);

        private bool SameScope(ScopeContext request) => request.TenantId == Scope.TenantId
            && request.WorkspaceId == Scope.WorkspaceId && request.ProjectId == Scope.ProjectId;
    }
}

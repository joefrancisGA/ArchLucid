using ArchLucid.Application.OperationalDependencies;
using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.AzureExtractor;
using ArchLucid.Core.InfraEvidence;

namespace ArchLucid.Application.Tests.OperationalDependencies;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class OperationalPrivateDnsLinkSimulationTests
{
    private const string Prefix = "/subscriptions/sub/resourcegroups/rg/providers/";
    private const string Client = Prefix + "microsoft.web/sites/orders";
    private const string Zone = Prefix + "microsoft.network/privatednszones/privatelink.blob.core.windows.net";
    private const string Vnet = Prefix + "microsoft.network/virtualnetworks/shared";
    private const string OtherVnet = Prefix + "microsoft.network/virtualnetworks/other";
    private const string Endpoint = Prefix + "microsoft.network/privateendpoints/orders";
    private const string Store = Prefix + "microsoft.storage/storageaccounts/orders";
    private const string Subnet = Vnet + "/subnets/app";
    private const string Retained = "verified-route-retained-in-model";
    private const string Lost = "all-evidenced-routes-lost-in-model";
    private static readonly DateTimeOffset From = new(2026, 11, 28, 0, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset To = From.AddDays(2);

    [Fact]
    public void Hosted_associations_select_only_one_zone_network_pair_without_a_named_link_row()
    {
        var fixture = new Fixture();
        Assert.Equal(2, fixture.Links.Count);
        Assert.Equal(fixture.Graph.Snapshot.SnapshotId, fixture.Link.Evidence.SnapshotId);
        Assert.Equal(AzureInventoryRelationshipAssociationTypes.PrivateDnsVnetLink, fixture.Link.Evidence.NativeRelationship);
        Assert.Null(fixture.Preview(fixture.Links.Single(link => link.Id != fixture.Link.Id).Id));
        var impact = fixture.Preview()!;
        Assert.Equal("unknown", Assert.Single(impact.Clients).DnsChange);
        Assert.Null(impact.PublicAccessTargetId);
        Assert.Contains("association-not-named-link-or-resolver-proof", impact.Limitations);
    }

    [Fact]
    public void Dns_only_distinguishes_the_only_known_private_route_from_an_independent_resolver()
    {
        var fixture = new Fixture();
        Assert.Equal(Lost, Assert.Single(fixture.Preview(witnesses: [fixture.Witness()])!.Clients).DnsChange);
        var witness = fixture.Witness() with { IndependentPrivate = AzurePrivateConnectivityState.Verified };
        var client = Assert.Single(fixture.Preview(witnesses: [witness])!.Clients);
        Assert.Equal(Retained, client.DnsChange);
        Assert.Contains("verified-alternate-private-resolver", client.VerifiedRoutes);
        Assert.Equal(witness.RecordId, Assert.Single(client.Evidence).RecordId);
        Assert.Null(client.PublicAccessChange);
    }

    [Fact]
    public void Either_change_retains_a_route_and_the_two_changes_together_remove_both_routes()
    {
        var fixture = new Fixture();
        var witness = fixture.Witness() with { PublicRouteVerified = true };
        var result = fixture.Preview(combined: true, witnesses: [witness])!;
        var client = Assert.Single(result.Clients);
        Assert.Equal(Retained, client.DnsChange);
        Assert.Equal(Retained, client.PublicAccessChange);
        Assert.Equal(Lost, client.CombinedChange);
        Assert.Equal("publicNetworkAccess", result.PublicAccessEvidence!.NativeRelationship);
        Assert.Contains("route-model-not-service-continuity", result.Limitations);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Nonexhaustive_or_configuration_only_alternatives_do_not_establish_route_loss(bool configurationOnly)
    {
        var fixture = new Fixture();
        var witness = fixture.Witness() with
        {
            PublicRouteVerified = true,
            AllAlternativeRoutesAccountedFor = configurationOnly,
            IndependentPrivate = configurationOnly ? AzurePrivateConnectivityState.ConfigurationSupported : null,
        };
        var client = Assert.Single(fixture.Preview(combined: true, witnesses: [witness])!.Clients);
        Assert.Equal(Retained, client.DnsChange);
        Assert.Equal(Retained, client.PublicAccessChange);
        Assert.Equal("unknown", client.CombinedChange);
    }

    [Theory]
    [InlineData("tenant")]
    [InlineData("workspace")]
    [InlineData("project")]
    [InlineData("snapshot")]
    [InlineData("version")]
    [InlineData("service")]
    [InlineData("window")]
    [InlineData("environment")]
    [InlineData("link")]
    [InlineData("client")]
    [InlineData("datastore")]
    public void Foreign_or_stale_route_witness_cannot_upgrade_coverage(string mismatch)
    {
        var fixture = new Fixture();
        var witness = fixture.Witness();
        witness = mismatch switch
        {
            "tenant" => witness with { Scope = witness.Scope with { TenantId = Guid.NewGuid() } },
            "workspace" => witness with { Scope = witness.Scope with { WorkspaceId = Guid.NewGuid() } },
            "project" => witness with { Scope = witness.Scope with { ProjectId = Guid.NewGuid() } },
            "snapshot" => witness with { Source = witness.Source with { SnapshotId = Guid.NewGuid() } },
            "version" => witness with { Source = witness.Source with { SourceVersion = "old" } },
            "service" => witness with { ServiceId = "other" },
            "window" => witness with { ToUtc = To.AddMinutes(-1) },
            "environment" => witness with { Environment = "staging" },
            "link" => witness with { LinkId = fixture.Links.Single(link => link.Id != fixture.Link.Id).Id },
            "client" => witness with { ClientId = "other" },
            _ => witness with { DatastoreId = "other" },
        };
        var client = Assert.Single(fixture.Preview(combined: true, witnesses: [witness])!.Clients);
        Assert.Equal("unknown", client.DnsChange);
        Assert.Equal("unknown", client.CombinedChange);
        Assert.Empty(client.Evidence);
    }

    [Fact]
    public void Conflicting_witnesses_are_retained_for_review_and_outcomes_are_unknown()
    {
        var fixture = new Fixture();
        var witness = fixture.Witness();
        var result = fixture.Preview(combined: true, witnesses:
            [witness, witness with { PublicRouteVerified = true, RecordId = "conflict" }])!;
        var client = Assert.Single(result.Clients);
        Assert.Equal("unknown", client.CombinedChange);
        Assert.Empty(client.VerifiedRoutes);
        Assert.Equal(2, client.Evidence.Count);
        Assert.Contains("conflicting-client-route-witnesses", result.Limitations);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("Disabled")]
    public void Missing_or_disabled_public_baseline_cannot_produce_a_combined_outcome(string? captured)
    {
        var fixture = new Fixture(captured);
        var result = fixture.Preview(combined: true, witnesses: [fixture.Witness()])!;
        Assert.Equal("dns-only-combination-not-evaluated", result.Status);
        var client = Assert.Single(result.Clients);
        Assert.Equal(Lost, client.DnsChange);
        Assert.Null(client.CombinedChange);
        Assert.Null(client.PublicAccessChange);
        Assert.Null(result.PublicAccessEvidence);
    }

    [Fact]
    public void Stale_association_remains_visible_but_does_not_produce_route_outcomes()
    {
        var fixture = new Fixture(capturedUtc: From.AddDays(-3));
        var result = fixture.Preview(combined: true, witnesses: [fixture.Witness()])!;
        Assert.Equal("dns-baseline-stale", result.Status);
        Assert.Empty(result.Clients);
    }

    private sealed class Fixture
    {
        public Fixture(string? capturedAccess = "Enabled", DateTimeOffset? capturedUtc = null)
        {
            var scope = new OperationalDependencyScope(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
            Guid snapshotId = Guid.NewGuid();
            Guid storageRow = Guid.NewGuid();
            var detail = new AzureInventorySnapshotDetailReadModel
            {
                Header = new AzureInventorySnapshotRecord { SnapshotId = snapshotId, TenantId = scope.TenantId, WorkspaceId = scope.WorkspaceId,
                    ProjectId = scope.ProjectId, CapturedUtc = (capturedUtc ?? From.AddHours(1)).UtcDateTime,
                    CaptureStatus = AzureInventoryCaptureStatus.Succeeded },
                Resources =
                [
                    Resource(Client, "Microsoft.Web/sites"), Resource(Zone, "Microsoft.Network/privateDnsZones"),
                    Resource(Vnet, "Microsoft.Network/virtualNetworks"), Resource(OtherVnet, "Microsoft.Network/virtualNetworks"),
                    Resource(Endpoint, "Microsoft.Network/privateEndpoints"), Resource(Subnet, "Microsoft.Network/virtualNetworks/subnets"),
                    Resource(Store, "Microsoft.Storage/storageAccounts", storageRow),
                ],
                Relationships =
                [
                    Edge(Zone, Vnet, AzureInventoryRelationshipAssociationTypes.PrivateDnsVnetLink),
                    Edge(Zone, OtherVnet, AzureInventoryRelationshipAssociationTypes.PrivateDnsVnetLink),
                    Edge(Client, Subnet, AzureInventoryRelationshipAssociationTypes.AppServiceToSubnet),
                    Edge(Endpoint, Zone, AzureInventoryRelationshipAssociationTypes.PeDnsZoneGroup),
                    Edge(Endpoint, Store, AzureInventoryRelationshipAssociationTypes.PrivateEndpointTarget),
                    Edge(Client, Store, "observedDependency"),
                ],
                Properties = capturedAccess is null ? [] :
                    [new AzureInventoryResourcePropertyReadModel { ResourceRowId = storageRow, PropertyKey = "publicNetworkAccess", PropertyValue = capturedAccess }],
            };
            Links = OperationalDependencyProjection.FromInventory(scope, detail, CancellationToken.None,
                includeDnsLinkCatalog: true)!.PrivateDnsLinks!.Options;
            Link = Links.Single(item => item.NetworkId == "arm:" + Vnet);
            Graph = OperationalDependencyProjection.FromInventory(scope, detail, CancellationToken.None, "arm:" + Store,
                dnsLinkId: Link.Id)!;

            AzureInventoryResourceRecord Resource(string armId, string type, Guid? row = null) => new()
            {
                TenantId = scope.TenantId, SnapshotId = snapshotId, ResourceRowId = row ?? Guid.NewGuid(),
                AzureResourceId = armId, ResourceType = type,
            };
        }

        public IReadOnlyList<OperationalPrivateDnsLinkOption> Links { get; }
        public OperationalPrivateDnsLinkOption Link { get; }
        public OperationalDependencyGraph Graph { get; }
        private OperationalDependencyCoverageRequest Request { get; } =
            OperationalDependencyCoverageRequest.TryCreate("arm:" + Client, "production", From, To, null)!;

        public OperationalDnsRouteWitness Witness() => new(Graph.Scope, Graph.Snapshot, Request.ServiceId, Request.Environment,
            From, To, Link.Id, "arm:" + Client, "arm:" + Store, AzurePrivateConnectivityState.Verified,
            null, false, true, "trusted-test-route");

        public OperationalPrivateDnsLinkImpact? Preview(string? linkId = null, bool combined = false, OperationalDnsRouteWitness[]? witnesses = null) =>
            OperationalPrivateDnsLinkSimulation.Evaluate(Graph, Request, OperationalDependencyCoverageEvaluator.Evaluate(Graph, Request)!.Assessment!,
                linkId ?? Link.Id, combined ? "arm:" + Store : null, witnesses ?? []);

        private static AzureInventoryResourceRelationshipReadModel Edge(string from, string to, string association) => new()
        {
            FromAzureResourceId = from, ToAzureResourceId = to, RelationshipType = association, ProvenanceKind = ProvenanceKind.ObservedFact,
        };
    }
}

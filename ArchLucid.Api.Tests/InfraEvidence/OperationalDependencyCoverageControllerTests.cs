using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Json;

using ArchLucid.Api.Controllers.InfraEvidence;
using ArchLucid.Api.Security;
using ArchLucid.Api.Support;
using ArchLucid.Application.InfraEvidence;
using ArchLucid.Application.OperationalDependencies;
using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.AzureExtractor;
using ArchLucid.Core.Manifest;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Persistence.ApplicationPorts.Architecture;
using ArchLucid.Core.Persistence.Ports;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Queries;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Moq;

namespace ArchLucid.Api.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class OperationalDependencyCoverageControllerTests
{
    [Fact]
    public async Task Denied_review_is_not_read_or_projected()
    {
        var fixture = new Fixture();
        Guid runId = Guid.NewGuid();
        fixture.Shares.Setup(gate => gate.EnsureRunReadAllowedAsync(It.IsAny<ControllerBase>(), It.IsAny<ClaimsPrincipal>(),
            fixture.Scope, runId, CancellationToken.None)).ReturnsAsync(new NotFoundResult());
        IActionResult result = await fixture.Controller.GetForRun(runId, null, null, null, null, null, CancellationToken.None);
        Assert.IsType<NotFoundResult>(result);
        fixture.VerifyNoMaterialReads();
    }

    [Fact]
    public async Task Snapshot_header_must_match_the_exact_scope_and_id_before_any_other_read()
    {
        var fixture = new Fixture();
        Guid snapshotId = Guid.NewGuid();
        fixture.BindSnapshot(snapshotId, inScope: false);
        var routeSource = new Mock<IOperationalPrivateRouteReceiptSource>(MockBehavior.Strict);
        fixture.RouteEvidence = new OperationalRouteEvidenceReader(routeSource.Object, TimeProvider.System);
        IActionResult result = await fixture.Controller.GetForSnapshot(snapshotId, null, null, null, null, null,
            Guid.NewGuid(), Guid.NewGuid(), CancellationToken.None, removePrivateDnsLink: new string('a', 64));
        Assert.Equal(StatusCodes.Status404NotFound, Assert.IsAssignableFrom<ObjectResult>(result).StatusCode);
        fixture.Shares.VerifyNoOtherCalls();
        routeSource.VerifyNoOtherCalls();
        fixture.VerifyNoMaterialReads();
    }

    [Fact]
    public async Task Optional_declaration_needs_its_own_share_decision_before_inventory_or_run_read()
    {
        var fixture = new Fixture();
        Guid snapshotId = Guid.NewGuid();
        Guid runId = Guid.NewGuid();
        fixture.BindSnapshot(snapshotId, inScope: true);
        fixture.Shares.Setup(gate => gate.EnsureRunReadAllowedAsync(It.IsAny<ControllerBase>(), It.IsAny<ClaimsPrincipal>(),
            fixture.Scope, runId, CancellationToken.None)).ReturnsAsync(new NotFoundResult());
        IActionResult result = await fixture.Controller.GetForSnapshot(snapshotId, null, null, null, null, null,
            runId, Guid.NewGuid(), CancellationToken.None);
        Assert.IsType<NotFoundResult>(result);
        fixture.VerifyNoMaterialReads();
    }

    [Fact]
    public async Task In_scope_inventory_returns_assessment_from_the_same_pinned_snapshot()
    {
        var fixture = new Fixture();
        Guid snapshotId = Guid.NewGuid();
        const string armId = "/subscriptions/sub/resourceGroups/rg/providers/microsoft.web/sites/orders";
        var observed = new DateTimeOffset(2026, 11, 25, 12, 0, 0, TimeSpan.Zero);
        fixture.ReturnInventory(snapshotId, armId, observed);
        IActionResult result = await fixture.Controller.GetForSnapshot(snapshotId, "arm:" + armId.ToLowerInvariant(), "production",
            observed.AddDays(-1), observed.AddDays(1), "DnsConfiguration", null, null, CancellationToken.None);
        var response = Assert.IsType<OperationalDependencyCoverageResponse>(Assert.IsType<OkObjectResult>(result).Value);
        var assessment = Assert.IsType<OperationalDependencyCoverageAssessment>(response.Assessment);
        Assert.Equal(snapshotId, Assert.Single(assessment.Sources).SnapshotId);
        Assert.Equal("unknown", Assert.Single(assessment.Classes).Status);
        Assert.Contains("DnsConfiguration: unknown", assessment.DiagramMermaid, StringComparison.Ordinal);
        Assert.Contains("Scoped absence: not established", assessment.ReportMarkdown, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Authorized_inventory_preview_does_not_promote_a_generic_observed_client_link_to_public_only()
    {
        var fixture = new Fixture();
        Guid snapshotId = Guid.NewGuid();
        const string client = "/subscriptions/sub/resourcegroups/rg/providers/microsoft.web/sites/orders";
        const string storage = "/subscriptions/sub/resourcegroups/rg/providers/microsoft.storage/storageaccounts/orders";
        var observed = new DateTimeOffset(2026, 11, 25, 12, 0, 0, TimeSpan.Zero);
        fixture.ReturnInventory(snapshotId, client, observed, storage);
        IActionResult result = await fixture.Controller.GetForSnapshot(snapshotId, "arm:" + client, "production",
            observed.AddDays(-1), observed.AddDays(1), null, null, null, CancellationToken.None, disablePublicAccessOn: "arm:" + storage);
        var response = Assert.IsType<OperationalDependencyCoverageResponse>(Assert.IsType<OkObjectResult>(result).Value);
        var impact = Assert.IsType<OperationalPublicAccessImpact>(response.PublicAccessSimulation);
        Assert.Equal("enabled", impact.RecordedPublicAccess);
        Assert.Equal(snapshotId, impact.BaselineEvidence!.SnapshotId);
        Assert.Equal("unknown", Assert.Single(impact.Clients).ModeledAvailabilityAfter);
        Assert.Null(impact.MaximumModeledCriticalClientOutages);
        Assert.Contains("dependency-coverage-incomplete", impact.Limitations);
        Assert.False(impact.TopologyComplete);
    }

    [Fact]
    public async Task Authorized_combined_preview_cites_both_captured_controls_without_promoting_configuration_to_route_proof()
    {
        var fixture = new Fixture();
        Guid snapshotId = Guid.NewGuid();
        const string prefix = "/subscriptions/sub/resourcegroups/rg/providers/";
        const string client = prefix + "microsoft.web/sites/orders";
        const string storage = prefix + "microsoft.storage/storageaccounts/orders";
        var observed = new DateTimeOffset(2026, 11, 25, 12, 0, 0, TimeSpan.Zero);
        fixture.ReturnInventory(snapshotId, client, observed, storage, includeDns: true);
        IActionResult catalog = await fixture.Controller.GetForSnapshot(snapshotId, null, null, null, null, null,
            null, null, CancellationToken.None);
        var options = Assert.IsType<OperationalDependencyCoverageResponse>(Assert.IsType<OkObjectResult>(catalog).Value);
        var link = Assert.Single(options.PrivateDnsLinks!);

        IActionResult evaluation = await fixture.Controller.GetForSnapshot(snapshotId, "arm:" + client, "production",
            observed.AddDays(-1), observed.AddDays(1), null, null, null, CancellationToken.None,
            disablePublicAccessOn: "arm:" + storage, removePrivateDnsLink: link.Id);
        var response = Assert.IsType<OperationalDependencyCoverageResponse>(Assert.IsType<OkObjectResult>(evaluation).Value);
        Assert.Null(response.PublicAccessSimulation);
        var impact = Assert.IsType<OperationalPrivateDnsLinkImpact>(response.PrivateDnsLinkSimulation);
        Assert.Equal(snapshotId, impact.Link.Evidence.SnapshotId);
        Assert.Equal(snapshotId, impact.PublicAccessEvidence!.SnapshotId);
        var route = Assert.Single(impact.Clients);
        Assert.Equal("unknown", route.DnsChange);
        Assert.Equal("unknown", route.PublicAccessChange);
        Assert.Equal("unknown", route.CombinedChange);
        Assert.Empty(route.VerifiedRoutes);

        IActionResult mismatched = await fixture.Controller.GetForSnapshot(snapshotId, "arm:" + client, "production",
            observed.AddDays(-1), observed.AddDays(1), null, null, null, CancellationToken.None,
            removePrivateDnsLink: new string('f', 64));
        Assert.Equal(StatusCodes.Status404NotFound, Assert.IsAssignableFrom<ObjectResult>(mismatched).StatusCode);
    }


    [Theory]
    [InlineData("fresh")]
    [InlineData("foreign-workspace")]
    [InlineData("foreign-version")]
    [InlineData("foreign-endpoint")]
    [InlineData("wrong-zone")]
    [InlineData("before-capture")]
    [InlineData("stale")]
    [InlineData("future")]
    [InlineData("expired")]
    [InlineData("tampered")]
    [InlineData("wrong-purpose")]
    [InlineData("wrong-key")]
    [InlineData("different-measurement")]
    [InlineData("configuration-only")]
    [InlineData("wrong-subresource")]
    [InlineData("conflicting-dns")]
    [InlineData("unprovisioned")]
    public async Task Staged_signed_route_only_upgrades_the_exact_authorized_observed_flow(string variant)
    {
        var fixture = new Fixture();
        Guid snapshotId = Guid.NewGuid();
        const string prefix = "/subscriptions/sub/resourcegroups/rg/providers/";
        const string network = prefix + "microsoft.network/";
        const string endpoint = network + "privateendpoints/orders";
        const string client = prefix + "microsoft.web/sites/orders";
        const string storage = prefix + "microsoft.storage/storageaccounts/orders";
        const string zone = network + "privatednszones/private.blob";
        const string vnet = network + "virtualnetworks/shared";
        const string version = "staging-v1";
        var captured = new DateTimeOffset(2026, 11, 25, 12, 0, 0, TimeSpan.Zero);
        var clock = new FixedClock(captured.AddMinutes(10));
        fixture.ReturnInventory(snapshotId, client, captured, storage, includeDns: true, captureVersion: version);
        using var tmp = new TemporaryEvidenceSpool();
        using var signer = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        using var otherSigner = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        const string keyId = "staging-route-observer";
        var context = new OperationalPrivateRouteReceiptContext(fixture.Scope.TenantId, fixture.Scope.WorkspaceId,
            fixture.Scope.ProjectId, snapshotId, version, "arm:" + client, "staging");
        string configRoot = SignedOperationalRouteEvidenceSource.SectionPath;
        string scopeKey = $"{configRoot}:Scopes:{context.TenantId:N}:{context.WorkspaceId:N}:{context.ProjectId:N}";
        IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            [$"{configRoot}:Enabled"] = "true",
            [$"{configRoot}:SpoolRoot"] = tmp.Root,
            [$"{scopeKey}:Enabled"] = variant == "unprovisioned" ? "false" : "true",
            [$"{scopeKey}:KeyId"] = keyId,
            [$"{scopeKey}:PublicKeyBase64"] = Convert.ToBase64String(signer.ExportSubjectPublicKeyInfo()),
        }).Build();

        var flow = new AzurePrivateFlow(context.TenantId, snapshotId, client,
            variant == "foreign-endpoint" ? endpoint + "-other" : endpoint,
            storage, "orders.blob.core.windows.net", "10.0.0.2", 50000, "10.0.0.4", 443, "Tcp");
        var observation = new AzurePrivateFlowMeasurement(
            variant == "different-measurement" ? flow with { DestinationIp = "10.0.0.5" } : flow,
            variant switch
            {
                "before-capture" => captured.AddMinutes(-1),
                "stale" => captured.AddMinutes(-6),
                "future" => captured.AddMinutes(11),
                _ => captured.AddMinutes(5),
            },
            variant != "configuration-only");
        var checks = new OperationalRouteChecks(
            new Dictionary<string, string>
            {
                ["privateLinkServiceConnections"] = JsonSerializer.Serialize(new[]
                {
                    new { properties = new { privateLinkServiceId = storage,
                        groupIds = new[] { variant == "wrong-subresource" ? "file" : "blob" },
                        privateLinkServiceConnectionState = new { status = "Approved" } } },
                }),
            },
            [flow.DestinationIp], [variant == "conflicting-dns" ? "10.0.0.5" : flow.DestinationIp], false, true, null, null,
            [new() { AddressPrefix = "10.0.0.0/24", NextHopType = "VnetLocal" }], true,
            new Dictionary<string, AzureInventoryReachabilityResourceProperties>(), [], true);
        var routedContext = variant switch
        {
            "foreign-workspace" => context with { WorkspaceId = Guid.NewGuid() },
            "foreign-version" => context with { SnapshotVersion = "staging-old" },
            _ => context,
        };
        var proof = new OperationalRouteAttestation(
            variant == "wrong-purpose" ? "different-purpose" : SignedOperationalRouteEvidenceSource.Purpose, 1, routedContext,
            captured.AddMinutes(8), captured.AddMinutes(variant == "expired" ? 9 : 12), flow, observation,
            variant == "wrong-zone" ? zone + "-other" : zone, vnet, checks);
        byte[] payload = JsonSerializer.SerializeToUtf8Bytes(proof);
        byte[] signature = (variant == "wrong-key" ? otherSigner : signer).SignData(payload, HashAlgorithmName.SHA256,
            DSASignatureFormat.IeeeP1363FixedFieldConcatenation);

        if (variant == "tampered")
            signature[0] ^= 1;
        byte[] published = JsonSerializer.SerializeToUtf8Bytes(new OperationalRouteEvidenceEnvelope(keyId, payload, signature));
        string filePath = await tmp.PublishAsync(context, published);
        fixture.RouteEvidence = new OperationalRouteEvidenceReader(new SignedOperationalRouteEvidenceSource(configuration, clock), clock);

        IActionResult catalog = await fixture.Controller.GetForSnapshot(snapshotId, null, null, null, null, null,
            null, null, CancellationToken.None);
        var options = Assert.IsType<OperationalDependencyCoverageResponse>(Assert.IsType<OkObjectResult>(catalog).Value);
        var link = Assert.Single(options.PrivateDnsLinks!);
        IActionResult combined = await fixture.Controller.GetForSnapshot(snapshotId, context.ServiceId, context.Environment,
            captured.AddHours(-1), captured.AddHours(1), null, null, null, CancellationToken.None,
            disablePublicAccessOn: "arm:" + storage, removePrivateDnsLink: link.Id);
        var response = Assert.IsType<OperationalDependencyCoverageResponse>(Assert.IsType<OkObjectResult>(combined).Value);
        var impact = Assert.IsType<OperationalPrivateDnsLinkImpact>(response.PrivateDnsLinkSimulation);
        var route = Assert.Single(impact.Clients);
        Assert.Equal("unknown", route.DnsChange);
        Assert.Equal("unknown", route.CombinedChange);

        if (variant == "fresh")
        {
            Assert.Equal("verified-route-retained-in-model", route.PublicAccessChange);
            Assert.Equal("uses-selected-dns-link", Assert.Single(route.VerifiedRoutes));
            Assert.StartsWith("signed-private-route:sha256:", Assert.Single(route.Evidence).RecordId);
        }
        else
        {
            Assert.Equal("unknown", route.PublicAccessChange);
            Assert.Empty(route.Evidence);
        }

        IActionResult ingress = await fixture.Controller.GetForSnapshot(snapshotId, context.ServiceId, context.Environment,
            captured.AddHours(-1), captured.AddHours(1), null, null, null, CancellationToken.None, disablePublicAccessOn: "arm:" + storage);
        var standalone = Assert.IsType<OperationalDependencyCoverageResponse>(Assert.IsType<OkObjectResult>(ingress).Value);
        var privateRoute = Assert.Single(Assert.IsType<OperationalPublicAccessImpact>(standalone.PublicAccessSimulation).Clients);
        Assert.Equal(variant is "fresh" or "wrong-zone" ? "verified-private" : "unknown", privateRoute.PathClassification);
        Assert.Equal("unknown", privateRoute.ModeledAvailabilityAfter);
        Assert.Equal(published, await File.ReadAllBytesAsync(filePath));
    }

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    [Theory]
    [InlineData("public-only")]
    [InlineData("independent-private")]
    [InlineData("foreign-project")]
    [InlineData("wrong-window")]
    [InlineData("wrong-purpose")]
    [InlineData("wrong-key")]
    [InlineData("expired")]
    [InlineData("duplicates")]
    public async Task Staged_route_set_proves_only_the_exact_bounded_alternatives(string variant)
    {
        var fixture = new Fixture();
        Guid id = Guid.NewGuid();
        const string prefix = "/subscriptions/sub/resourcegroups/rg/providers/";
        const string client = prefix + "microsoft.web/sites/orders";
        const string target = prefix + "microsoft.storage/storageaccounts/orders";
        var captured = new DateTimeOffset(2026, 12, 3, 12, 0, 0, TimeSpan.Zero);
        var clock = new FixedClock(captured.AddMinutes(5));
        fixture.ReturnInventory(id, client, captured, target, includeDns: true, captureVersion: "route-set-v1");
        var raw = await fixture.Controller.GetForSnapshot(id, null, null, null, null, null, null, null, CancellationToken.None);
        var catalog = Assert.IsType<OperationalDependencyCoverageResponse>(Assert.IsType<OkObjectResult>(raw).Value);
        string link = Assert.Single(catalog.PrivateDnsLinks!).Id;

        using var tmp = new TemporaryEvidenceSpool();
        using var signer = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        using var unrelated = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var context = new OperationalPrivateRouteReceiptContext(fixture.Scope.TenantId, fixture.Scope.WorkspaceId,
            fixture.Scope.ProjectId, id, "route-set-v1", "arm:" + client, "staging");
        string root = SignedOperationalRouteSetSource.SectionPath;
        string project = $"{root}:Scopes:{context.TenantId:N}:{context.WorkspaceId:N}:{context.ProjectId:N}";
        IConfiguration cfg = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            [$"{root}:Enabled"] = "true", [$"{root}:SpoolRoot"] = tmp.Root,
            [$"{project}:Enabled"] = "true", [$"{project}:KeyId"] = "route-set-stage",
            [$"{project}:PublicKeyBase64"] = Convert.ToBase64String(signer.ExportSubjectPublicKeyInfo()),
        }).Build();
        bool independent = variant == "independent-private";
        var route = new OperationalRouteSetObservation("arm:" + client, "arm:" + target, link,
            !independent, independent, true, true, "staged-bounded-measurement");
        DateTimeOffset from = captured.AddMinutes(-1), to = captured.AddMinutes(8);
        var receipt = new OperationalRouteSetReceipt(
            variant == "foreign-project" ? context with { ProjectId = Guid.NewGuid() } : context,
            from, variant == "wrong-window" ? to.AddSeconds(1) : to, captured.AddMinutes(2),
            variant == "expired" ? clock.GetUtcNow() : captured.AddMinutes(9),
            variant == "duplicates" ? [route, route] : [route, route with { LinkId = null, SelectedResolverExcluded = false }]);
        byte[] json = JsonSerializer.SerializeToUtf8Bytes(new OperationalRouteSetAttestation(
            variant == "wrong-purpose" ? SignedOperationalRouteEvidenceSource.Purpose : SignedOperationalRouteSetSource.Purpose,
            1, captured.AddMinutes(3), receipt));
        byte[] envelope = JsonSerializer.SerializeToUtf8Bytes(new OperationalRouteEvidenceEnvelope("route-set-stage", json,
            (variant == "wrong-key" ? unrelated : signer).SignData(json, HashAlgorithmName.SHA256, DSASignatureFormat.IeeeP1363FixedFieldConcatenation)));
        string file = await tmp.PublishAsync(context, envelope, ".route-set.json");
        fixture.RouteEvidence = new OperationalRouteEvidenceReader(Mock.Of<IOperationalPrivateRouteReceiptSource>(), clock,
            new SignedOperationalRouteSetSource(cfg, clock));

        var combined = await fixture.Controller.GetForSnapshot(id, "arm:" + client, "staging", from, to, null, null, null,
            CancellationToken.None, disablePublicAccessOn: "arm:" + target, removePrivateDnsLink: link);
        var body = Assert.IsType<OperationalDependencyCoverageResponse>(Assert.IsType<OkObjectResult>(combined).Value);
        var modeled = Assert.Single(Assert.IsType<OperationalPrivateDnsLinkImpact>(body.PrivateDnsLinkSimulation).Clients);
        var ingress = await fixture.Controller.GetForSnapshot(id, "arm:" + client, "staging", from, to, null, null, null,
            CancellationToken.None, disablePublicAccessOn: "arm:" + target);
        var standalone = Assert.IsType<OperationalDependencyCoverageResponse>(Assert.IsType<OkObjectResult>(ingress).Value);
        var path = Assert.Single(Assert.IsType<OperationalPublicAccessImpact>(standalone.PublicAccessSimulation).Clients);

        if (variant is "public-only" or "independent-private")
        {
            Assert.Equal("verified-route-retained-in-model", modeled.DnsChange);
            Assert.Equal(independent ? "verified-route-retained-in-model" : "all-evidenced-routes-lost-in-model", modeled.CombinedChange);
            Assert.Equal(independent ? "verified-private" : "public-only", path.PathClassification);
            Assert.StartsWith("signed-route-set:sha256:", Assert.Single(modeled.Evidence).RecordId);
        }
        else
        {
            Assert.Equal("unknown", modeled.CombinedChange);
            Assert.Equal("unknown", path.PathClassification);
            Assert.Empty(modeled.Evidence);
        }

        Assert.Equal(envelope, await File.ReadAllBytesAsync(file));
    }

    [Fact]
    public async Task Denied_reads_never_open_the_provisioned_continuity_evidence_source()
    {
        var fixture = new Fixture();
        var receipts = new Mock<IOperationalContinuityEvidenceSource>(MockBehavior.Strict);
        fixture.Continuity = new OperationalContinuityPreviewReader(receipts.Object, TimeProvider.System);
        Guid run = Guid.NewGuid();
        Guid snapshot = Guid.NewGuid();
        fixture.Shares.Setup(gate => gate.EnsureRunReadAllowedAsync(It.IsAny<ControllerBase>(),
            It.IsAny<ClaimsPrincipal>(), fixture.Scope, run, CancellationToken.None)).ReturnsAsync(new NotFoundResult());
        fixture.BindSnapshot(snapshot, inScope: false);

        var architecture = await fixture.Controller.GetForRun(run, "orders", "staging",
            DateTimeOffset.UtcNow.AddHours(-1), DateTimeOffset.UtcNow, null, CancellationToken.None);
        Assert.IsType<NotFoundResult>(architecture);
        var inventory = await fixture.Controller.GetForSnapshot(snapshot, "orders", "staging",
            DateTimeOffset.UtcNow.AddHours(-1), DateTimeOffset.UtcNow, null, null, null, CancellationToken.None);
        Assert.Equal(StatusCodes.Status404NotFound, Assert.IsAssignableFrom<ObjectResult>(inventory).StatusCode);
        receipts.VerifyNoOtherCalls();
    }

    private sealed class TemporaryEvidenceSpool : IDisposable
    {
        public string Root { get; } = Directory.CreateTempSubdirectory("fnd119-route-").FullName;

        public async Task<string> PublishAsync(OperationalPrivateRouteReceiptContext context, byte[] bytes, string suffix = ".json")
        {
            string directory = Path.Combine(Root, context.TenantId.ToString("N"), context.WorkspaceId.ToString("N"),
                context.ProjectId.ToString("N"));
            Directory.CreateDirectory(directory);
            string path = Path.Combine(directory, context.SnapshotId.ToString("N") + suffix);
            await File.WriteAllBytesAsync(path, bytes);
            return path;
        }

        public void Dispose() => Directory.Delete(Root, recursive: true);
    }

    private sealed class Fixture
    {
        public readonly ScopeContext Scope = new() { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() };
        public readonly Mock<IArchitectureShareAccessGate> Shares = new(MockBehavior.Strict);
        private readonly Mock<IAuthorityQueryService> _authority = new(MockBehavior.Strict);
        private readonly Mock<IArchitectureDiagramReconciliationRepository> _reconciliation = new(MockBehavior.Strict);
        private readonly Mock<IRunRepository> _runs = new(MockBehavior.Strict);
        private readonly Mock<IGraphSnapshotRepository> _graphs = new(MockBehavior.Strict);
        private readonly Mock<IAzureInventorySnapshotRepository> _inventory = new(MockBehavior.Strict);

        public OperationalRouteEvidenceReader? RouteEvidence { get; set; }
        public OperationalContinuityPreviewReader? Continuity { get; set; }

        public OperationalDependencyCoverageController Controller => new(
            Mock.Of<IScopeContextProvider>(provider => provider.GetCurrentScope() == Scope), Shares.Object,
            _inventory.Object, _authority.Object, Mock.Of<IManifestHashService>(),
            _reconciliation.Object, Mock.Of<IInfraEvidenceRunReadAccess>(),
            new OperationalDependencyGraphQuery(_runs.Object, _graphs.Object, _inventory.Object), RouteEvidence, Continuity)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() },
        };

        public void BindSnapshot(Guid id, bool inScope) => _inventory.Setup(repo => repo.TryGetBySnapshotIdAsync(
            Scope, id, CancellationToken.None)).ReturnsAsync(new AzureInventorySnapshotRecord
            {
                SnapshotId = id, TenantId = Scope.TenantId, WorkspaceId = Scope.WorkspaceId,
                ProjectId = inScope ? Scope.ProjectId : Guid.NewGuid(),
            }).Verifiable();

        public void ReturnInventory(Guid id, string armId, DateTimeOffset observed, string? storage = null,
            bool includeDns = false, string? captureVersion = null)
        {
            BindSnapshot(id, inScope: true);
            const string network = "/subscriptions/sub/resourcegroups/rg/providers/microsoft.network/";
            Guid storageRowId = Guid.NewGuid();
            List<AzureInventoryResourceRecord> resources = [Resource(armId, "Microsoft.Web/sites")];
            List<AzureInventoryResourceRelationshipReadModel> relationships = [];

            if (storage is not null)
            {
                resources.Add(Resource(storage, "Microsoft.Storage/storageAccounts", storageRowId));
                relationships.Add(Edge(armId, storage, "observedDependency"));

                if (includeDns)
                {
                    const string zone = network + "privatednszones/private.blob";
                    const string vnet = network + "virtualnetworks/shared";
                    const string endpoint = network + "privateendpoints/orders";
                    const string subnet = vnet + "/subnets/app";
                    resources.AddRange([Resource(zone, "Microsoft.Network/privateDnsZones"), Resource(vnet, "Microsoft.Network/virtualNetworks"),
                        Resource(endpoint, "Microsoft.Network/privateEndpoints"), Resource(subnet, "Microsoft.Network/virtualNetworks/subnets")]);
                    relationships.AddRange([Edge(zone, vnet, AzureInventoryRelationshipAssociationTypes.PrivateDnsVnetLink),
                        Edge(endpoint, zone, AzureInventoryRelationshipAssociationTypes.PeDnsZoneGroup),
                        Edge(endpoint, storage, AzureInventoryRelationshipAssociationTypes.PrivateEndpointTarget),
                        Edge(armId, subnet, AzureInventoryRelationshipAssociationTypes.AppServiceToSubnet)]);
                }
            }
            _reconciliation.Setup(repo => repo.ListRunIdsBySnapshotAsync(Scope.TenantId, id, CancellationToken.None))
                .ReturnsAsync(Array.Empty<Guid>());
            _inventory.Setup(repo => repo.TryGetCanonicalSnapshotDetailAsync(It.Is<ScopeContext>(candidate =>
                candidate.TenantId == Scope.TenantId && candidate.WorkspaceId == Scope.WorkspaceId && candidate.ProjectId == Scope.ProjectId),
                id, CancellationToken.None)).ReturnsAsync(new AzureInventorySnapshotDetailReadModel
                {
                    Header = new AzureInventorySnapshotRecord
                    {
                        SnapshotId = id, TenantId = Scope.TenantId, WorkspaceId = Scope.WorkspaceId, ProjectId = Scope.ProjectId,
                        CapturedUtc = observed.UtcDateTime, CaptureStatus = AzureInventoryCaptureStatus.Succeeded,
                        CaptureVersion = captureVersion ?? "staging-baseline",
                    },
                    Resources = resources,
                    Properties = storage is null ? [] : [new AzureInventoryResourcePropertyReadModel
                    {
                        ResourceRowId = storageRowId, PropertyKey = "publicNetworkAccess", PropertyValue = "Enabled",
                    }],
                    Relationships = relationships,
                });

            AzureInventoryResourceRecord Resource(string resourceId, string type, Guid? rowId = null) => new()
            {
                SnapshotId = id, TenantId = Scope.TenantId, ResourceRowId = rowId ?? Guid.NewGuid(),
                AzureResourceId = resourceId, ResourceType = type,
            };

            static AzureInventoryResourceRelationshipReadModel Edge(string from, string to, string relationship) => new()
            {
                FromAzureResourceId = from, ToAzureResourceId = to, RelationshipType = relationship,
                ProvenanceKind = ProvenanceKind.ObservedFact,
            };
        }

        public void VerifyNoMaterialReads()
        {
            _authority.VerifyNoOtherCalls();
            _reconciliation.VerifyNoOtherCalls();
            _runs.VerifyNoOtherCalls();
            _graphs.VerifyNoOtherCalls();
            _inventory.Verify();
            _inventory.Verify(repo => repo.TryGetCanonicalSnapshotDetailAsync(It.IsAny<ScopeContext>(), It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()), Times.Never);
        }
    }
}

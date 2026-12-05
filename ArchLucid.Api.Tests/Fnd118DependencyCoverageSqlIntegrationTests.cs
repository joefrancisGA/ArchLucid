using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;

using ArchLucid.Api.Tests.Billing;
using ArchLucid.Application.Common;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Contracts.Persistence.Graph;
using ArchLucid.Core.Authorization;
using ArchLucid.Core.AzureExtractor;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Persistence.ApplicationPorts.Architecture;
using ArchLucid.Core.Scoping;
using ArchLucid.KnowledgeGraph;
using ArchLucid.Persistence.Data.Repositories;
using ArchLucid.Persistence.InfraEvidence;
using ArchLucid.Persistence.Models;
using ArchLucid.TestSupport;

using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;

using Xunit.Abstractions;

namespace ArchLucid.Api.Tests;

[Trait("Category", "Integration")]
[Trait("Suite", "Core")]
[Collection("ArchLucidEnvMutation")]
public sealed partial class Fnd118DependencyCoverageSqlIntegrationTests(ITestOutputHelper output)
{
    private const string Label = "fnd118-orders";
    private const string RecordId = "fnd118-orders-native-dependency";
    private const string Subscription = "aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee";
    private const string Arm = "/subscriptions/" + Subscription + "/resourceGroups/fnd118/providers/";
    private const string Site = Arm + "Microsoft.Web/sites/" + Label;
    private const string Storage = Arm + "Microsoft.Storage/storageAccounts/fnd118orders";
    private static readonly JsonSerializerOptions Json = IntegrationTestBase.CreateApiJsonOptions();
    private static readonly GreenfieldIntegrationTenantScope.Scope Default = new(
        ScopeIds.DefaultTenant, ScopeIds.DefaultWorkspace, ScopeIds.DefaultProject);

    [SkippableFact]
    public async Task Both_products_preserve_scoped_coverage_and_native_evidence_through_authenticated_http()
    {
        Skip.If(string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(TestDatabaseEnvironment.ApiIntegrationSqlEnvironmentVariable))
            && string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(TestDatabaseEnvironment.PersistenceSqlEnvironmentVariable))
            && !OperatingSystem.IsWindows(), "Requires disposable SQL Server integration infrastructure.");

        using CancellationTokenSource budget = new(TimeSpan.FromSeconds(160));
        CancellationToken ct = budget.Token;
        await using CoverageFactory factory = new();
        await factory.InitializeAsync();
        Guid ownerId = Guid.NewGuid();
        using HttpClient owner = CreateReader(factory, Default, ArchLucidRoles.Admin, ownerId);
        using var storage = factory.Services.CreateScope();
        var services = storage.ServiceProvider;
        var sibling = Default with { ProjectId = Guid.NewGuid() };
        var free = GreenfieldIntegrationTenantScope.CreateUniqueScope();
        await GreenfieldIntegrationTenantScope.EnsureScopeAsync(factory.SqlConnectionString, Default, ct);
        await GreenfieldIntegrationTenantScope.EnsureScopeAsync(factory.SqlConnectionString, sibling, ct);
        await GreenfieldIntegrationTenantScope.EnsureScopeAsync(factory.SqlConnectionString, free, ct);
        await ExecuteAsync(factory, "UPDATE dbo.Tenants SET Tier=N'Free' WHERE Id=@id", free.TenantId, ct);

        Guid architecture = await SeedRestrictedArchitectureAsync(factory, services, ownerId, ct);
        DateTimeOffset now = TimeProvider.System.GetUtcNow();
        Guid graphId = Guid.Empty;
        Guid runId = await AdvisoryIntegrationSeed.SeedDefaultScopeAuthorityRunAsync(services, ct, pinTemporalSnapshotChain: true,
            configureGraph: (run, graph) =>
            {
                run.ArchitectureId = architecture;
                graphId = graph.GraphSnapshotId;
                graph.Nodes =
                [
                    Node(Label, "Microsoft.Web/sites", Site),
                    Node("fnd118orders", "Microsoft.Storage/storageAccounts", Storage),
                ];
                graph.Edges =
                [
                    new GraphEdge { EdgeId = RecordId, FromNodeId = Label, ToNodeId = "fnd118orders",
                        EdgeType = GraphEdgeTypes.DependsOn, ProvenanceKind = ProvenanceKind.ObservedFact.ToString() },
                ];
            });

        Guid snapshot = await SeedInventoryAsync(services, Default, now.AddMinutes(-5), partial: true, ct);
        Guid siblingSnapshot = await SeedInventoryAsync(services, sibling, now.AddMinutes(-5), partial: false, ct);
        Guid freeSnapshot = await SeedInventoryAsync(services, free, now.AddMinutes(-5), partial: false, ct);
        string runRoute = $"/v1/runs/{runId:D}/operational-dependency-coverage";
        string snapshotRoute = InventoryRoute(snapshot);

        output.WriteLine("FND118: mounted Architecture and SecureNow catalogs, scope and native evidence");
        OperationalDependencyCoverageAssessment run = await ReadAssessmentAsync(owner, runRoute, now, ct);
        Assert.Equal(graphId, Assert.Single(run.Sources).SnapshotId);
        var runEdge = Assert.Single(run.Relationships);
        Assert.Equal("verified", runEdge.Status);
        Assert.Equal(graphId, runEdge.Evidence.SnapshotId);
        Assert.Equal(RecordId, runEdge.Evidence.RecordId);
        AssertCoverageParity(run, runEdge);

        OperationalDependencyCoverageAssessment inventory = await ReadAssessmentAsync(owner, snapshotRoute, now, ct);
        Assert.Equal(snapshot, Assert.Single(inventory.Sources).SnapshotId);
        var edge = Assert.Single(inventory.Relationships);
        Assert.Equal("verified", edge.Status);
        Assert.Equal(snapshot, edge.Evidence.SnapshotId);
        Assert.Equal(AzureInventoryRelationshipAssociationTypes.ObservedDependency, edge.Evidence.NativeRelationship);
        Assert.StartsWith(Uri.EscapeDataString(Site.ToLowerInvariant()) + "|", edge.Evidence.RecordId, StringComparison.Ordinal);
        AssertCoverageParity(inventory, edge);
        var dns = Assert.Single(inventory.Classes, row => row.DependencyClass == "DnsConfiguration");
        var external = Assert.Single(inventory.Classes, row => row.DependencyClass == "ExternalIntegration");
        Assert.Equal("unknown", external.Status);
        Assert.Contains("unobserved-external-dependencies-may-exist", external.Reasons);
        Assert.Contains("capture-reported-gaps", dns.Reasons);
        Assert.Contains("capture-reported-insufficient-permissions", dns.Reasons);
        Assert.Contains("capture-contains-unsupported-resource-types", dns.Reasons);

        string query = Query(inventory.ServiceId, now);
        var stale = await ReadAsync(owner, snapshotRoute + Query(inventory.ServiceId, now.AddDays(10)), ct);
        Assert.Equal("stale", Assert.Single(stale.Assessment!.Relationships).Status);
        await AssertStatusAsync(owner, snapshotRoute + query + "&trustedChecks=%5B%7B%22status%22%3A%22absent%22%7D%5D",
            HttpStatusCode.BadRequest, ct);
        var withoutTrustedChecks = await ReadAsync(owner, snapshotRoute + query, ct);
        Assert.DoesNotContain(withoutTrustedChecks.Assessment!.Classes, row => row.CanAssertScopedAbsence);
        Assert.Equal("unknown", Assert.Single(withoutTrustedChecks.Assessment.Classes,
            row => row.DependencyClass == "DnsConfiguration").Status);

        output.WriteLine("FND118: policy, sibling project, entitlement, independent declaration, and seal controls");
        using HttpClient foreign = CreateReader(factory, sibling, ArchLucidRoles.Admin);
        Assert.NotEmpty((await ReadAsync(foreign, InventoryRoute(siblingSnapshot), ct)).Targets);
        await AssertStatusAsync(foreign, runRoute, HttpStatusCode.NotFound, ct);
        await AssertStatusAsync(foreign, snapshotRoute, HttpStatusCode.NotFound, ct);
        await AssertStatusAsync(owner, InventoryRoute(siblingSnapshot), HttpStatusCode.NotFound, ct);

        using HttpClient unshared = CreateReader(factory, Default, ArchLucidRoles.Reader);
        Assert.NotEmpty((await ReadAsync(unshared, snapshotRoute, ct)).Targets);
        await AssertStatusAsync(unshared, runRoute, HttpStatusCode.NotFound, ct);
        string declaration = $"declarationRunId={runId:D}&declarationGraphId={graphId:D}";
        await AssertStatusAsync(unshared, snapshotRoute + "?" + declaration, HttpStatusCode.NotFound, ct);
        await AssertStatusAsync(owner, snapshotRoute + $"?declarationRunId={runId:D}", HttpStatusCode.BadRequest, ct);
        await AssertStatusAsync(owner, snapshotRoute + $"?declarationRunId={runId:D}&declarationGraphId={Guid.NewGuid():D}",
            HttpStatusCode.NotFound, ct);
        var overlay = await ReadAsync(owner, snapshotRoute + query + "&" + declaration, ct);
        Assert.Contains(overlay.Assessment!.Sources, source => source.SnapshotId == graphId);
        Assert.Contains(overlay.Assessment.Sources, source => source.SnapshotId == snapshot);

        using HttpClient ineligible = CreateReader(factory, free, ArchLucidRoles.Admin);
        await AssertStatusAsync(ineligible, InventoryRoute(freeSnapshot), HttpStatusCode.Forbidden, ct);
        using HttpClient anonymous = factory.CreateClient();
        await AssertStatusAsync(anonymous, runRoute, HttpStatusCode.Unauthorized, ct);
        await AssertStatusAsync(anonymous, snapshotRoute, HttpStatusCode.Unauthorized, ct);

        await ExecuteAsync(factory, """
            UPDATE dbo.GoldenManifests SET ManifestHash=REPLICATE('0', 64)
            WHERE RunId=@id AND TenantId=@tenant AND WorkspaceId=@workspace AND ProjectId=@project;
            """, runId, ct);
        await AssertStatusAsync(owner, runRoute, HttpStatusCode.Conflict, ct);
        await AssertStatusAsync(owner, snapshotRoute + "?" + declaration, HttpStatusCode.Conflict, ct);
    }

    private static async Task<Guid> SeedRestrictedArchitectureAsync(CoverageFactory factory, IServiceProvider services,
        Guid ownerId, CancellationToken ct)
    {
        Guid architecture = Guid.NewGuid();
        await ExecuteAsync(factory, """
            INSERT INTO dbo.Architectures
                (ArchitectureId, TenantId, WorkspaceId, ScopeProjectId, DisplayName, RestrictToShares, CreatedUtc, UpdatedUtc)
            VALUES (@id, @tenant, @workspace, @project, N'FND118 restricted dependency fixture', 1, SYSUTCDATETIME(), SYSUTCDATETIME());
            """, architecture, ct);
        await ExecuteAsync(factory, """
            INSERT INTO dbo.PlatformUsers (Id, PrimaryEmail, DisplayName, Status, CreatedUtc, UpdatedUtc)
            VALUES (@actor, N'fnd118-owner@example.invalid', N'FND118 owner', N'Active', SYSUTCDATETIME(), SYSUTCDATETIME());
            """, architecture, ct, ownerId);
        // The share is keyed to the signed JWT actor, not the legacy PlatformUsers foreign key.
        ScopeContext ownerScope = new() { TenantId = Default.TenantId, WorkspaceId = Default.WorkspaceId, ProjectId = Default.ProjectId };
        var shares = services.GetRequiredService<IArchitectureShareRepository>();
        await shares.UpsertAsync(ownerScope, new ArchitectureShareRecord
        {
            ArchitectureId = architecture,
            ActorOid = ActorContextKeys.JwtActorKeyPrefix + ownerId.ToString("D"),
            Role = ArchitectureShareRoles.Admin,
            GrantedBy = "fnd118-fixture",
            GrantedUtc = TimeProvider.System.GetUtcNow().UtcDateTime,
        }, ct);
        return architecture;
    }

    private static async Task<OperationalDependencyCoverageAssessment> ReadAssessmentAsync(HttpClient client, string route,
        DateTimeOffset now, CancellationToken ct)
    {
        var catalog = await ReadAsync(client, route, ct);
        Assert.Null(catalog.Assessment);
        string target = Assert.Single(catalog.Targets, node => node.Label == Label).Id;
        var response = await ReadAsync(client, route + Query(target, now), ct);
        Assert.NotNull(response.Assessment);
        Assert.Equal(target, response.Assessment.ServiceId);
        Assert.Equal("production", response.Assessment.Environment);
        return response.Assessment;
    }

    private static void AssertCoverageParity(OperationalDependencyCoverageAssessment assessment, OperationalDependencyCoverageEdge edge)
    {
        var service = Assert.Single(assessment.Classes, row => row.DependencyClass == "Service");
        var dns = Assert.Single(assessment.Classes, row => row.DependencyClass == "DnsConfiguration");
        Assert.Equal("partial", service.Status);
        Assert.Equal("unknown", dns.Status);
        Assert.False(dns.CanAssertScopedAbsence);
        Assert.False(service.CanAssertScopedAbsence);
        Assert.False(string.IsNullOrWhiteSpace(dns.ReadOnlyVerification));
        Assert.Contains("DnsConfiguration: unknown", assessment.DiagramMermaid, StringComparison.Ordinal);
        Assert.Contains(edge.Evidence.RecordId, assessment.ReportMarkdown, StringComparison.Ordinal);
        Assert.Contains("Scoped absence: not established", assessment.ReportMarkdown, StringComparison.Ordinal);
    }

    private static async Task<Guid> SeedInventoryAsync(IServiceProvider services, GreenfieldIntegrationTenantScope.Scope owner,
        DateTimeOffset at, bool partial, CancellationToken ct, bool networkAttachment = false)
    {
        ScopeContext scope = new() { TenantId = owner.TenantId, WorkspaceId = owner.WorkspaceId, ProjectId = owner.ProjectId };
        var packages = services.GetRequiredService<IAzureExtractorPackageRepository>();
        var snapshots = services.GetRequiredService<IAzureInventorySnapshotRepository>();
        Guid packageId = Guid.NewGuid();
        Guid snapshotId = Guid.NewGuid();
        await packages.InsertAsync(new AzureExtractorPackageRecord
        {
            PackageId = packageId, TenantId = scope.TenantId, WorkspaceId = scope.WorkspaceId, ProjectId = scope.ProjectId,
            CreatedUtc = at.UtcDateTime, CollectionTimestampUtc = at.UtcDateTime, SchemaVersion = 1,
            OriginalFileName = "fnd118-fixture.zip", ManifestJson = "{}", PackageBytes = [0x50, 0x4b],
        }, ct);
        await snapshots.InsertHeaderAsync(new AzureInventorySnapshotRecord
        {
            SnapshotId = snapshotId, PackageId = packageId, TenantId = scope.TenantId, WorkspaceId = scope.WorkspaceId,
            ProjectId = scope.ProjectId, CaptureStatus = AzureInventoryCaptureStatus.Pending, CaptureVersion = "1",
            CapturedUtc = at.UtcDateTime, CreatedUtc = at.UtcDateTime, UpdatedUtc = at.UtcDateTime, SubscriptionId = Subscription,
        }, ct);
        string dependency = networkAttachment ? ContinuitySubnet : Storage;
        string dependencyType = networkAttachment ? "Microsoft.Network/virtualNetworks/subnets" : "Microsoft.Storage/storageAccounts";
        var resources = new List<AzureInventoryResourceRecord> { Resource(Site, "Microsoft.Web/sites"), Resource(dependency, dependencyType) };
        const string unknownId = Arm + "Microsoft.Unknown/widgets/fnd118";
        const string unknownType = "Microsoft.Unknown/widgets";
        if (partial)
            resources.Add(Resource(unknownId, unknownType, unknown: true));
        await snapshots.MaterializeSnapshotAsync(scope, snapshotId, new AzureInventorySnapshotMaterializeWriteRequest
        {
            CaptureStatus = partial ? AzureInventoryCaptureStatus.Partial : AzureInventoryCaptureStatus.Succeeded,
            CaptureMethod = AzureInventoryCaptureMethod.CustomerScript, SubscriptionId = Subscription,
            ResourceCount = resources.Count, RelationshipCount = 1, Resources = resources,
            // SQL reconstructs IsUnknownType from the materialized unknown-resource row.
            UnknownResources = partial ? [new() { AzureResourceId = unknownId, ResourceType = unknownType }] : [],
            WarningCount = partial ? 1 : 0, CompletenessWarningsJson = partial ? "[\"insufficient-permission\"]" : null,
            Relationships =
            [
                new AzureInventoryResourceRelationshipWrite
                {
                    FromAzureResourceId = Site, ToAzureResourceId = dependency,
                    RelationshipType = networkAttachment ? AzureInventoryRelationshipAssociationTypes.AppServiceToSubnet
                        : AzureInventoryRelationshipAssociationTypes.ObservedDependency,
                    ProvenanceKind = ProvenanceKind.ObservedFact,
                },
            ],
        }, ct);
        return snapshotId;

        AzureInventoryResourceRecord Resource(string id, string type, bool unknown = false) =>
            new() { ResourceRowId = Guid.NewGuid(), SnapshotId = snapshotId, TenantId = scope.TenantId,
                AzureResourceId = id, ResourceType = type, SubscriptionId = Subscription, IsUnknownType = unknown };
    }

    private static GraphNode Node(string name, string type, string resourceId) => new()
    {
        NodeId = name, NodeType = GraphNodeTypes.TopologyResource, Label = name,
        Properties = new Dictionary<string, string> { ["arm.id"] = resourceId, ["arm.type"] = type },
    };

    private static string Query(string target, DateTimeOffset now) =>
        "?serviceId=" + Uri.EscapeDataString(target) + "&environment=production&fromUtc=" + Timestamp(now.AddDays(-11))
        + "&toUtc=" + Timestamp(now.AddMinutes(15)) + "&dependencyClasses=Service,DnsConfiguration,ExternalIntegration";

    private static string Timestamp(DateTimeOffset value) =>
        Uri.EscapeDataString(value.UtcDateTime.ToString("O", CultureInfo.InvariantCulture));

    private static string InventoryRoute(Guid snapshot) => $"/v1/infra-evidence/snapshots/{snapshot:D}/operational-dependency-coverage";

    private static HttpClient CreateReader(CoverageFactory factory, GreenfieldIntegrationTenantScope.Scope scope, string role, Guid? actor = null)
    {
        HttpClient client = factory.CreateClient();
        GreenfieldIntegrationTenantScope.WireScope(client, scope);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            JwtLocalSigningIntegrationTestTokens.MintBearerJwt(File.ReadAllText(factory.PrivatePemPath),
                JwtLocalSigningWebAppFactory.JwtLocalTestIssuer, JwtLocalSigningWebAppFactory.JwtLocalTestAudience,
                "FND118 " + role, [role], scope.TenantId, scope.WorkspaceId, scope.ProjectId, actor ?? Guid.NewGuid()));
        return client;
    }

    private static async Task<OperationalDependencyCoverageResponse> ReadAsync(HttpClient client, string route, CancellationToken ct)
    {
        using HttpResponseMessage response = await client.GetAsync(route, ct);
        await response.EnsureSuccessForTestAsync();
        return await response.ReadJsonForTestAsync<OperationalDependencyCoverageResponse>(Json, ct);
    }

    private static async Task AssertStatusAsync(HttpClient client, string route, HttpStatusCode status, CancellationToken ct)
    {
        using HttpResponseMessage response = await client.GetAsync(route, ct);
        string body = await response.Content.ReadAsStringAsync(ct);
        Assert.True(response.StatusCode == status, $"Expected {(int)status} for {route}; got {(int)response.StatusCode}. {body}");
        Assert.DoesNotContain(Label, body, StringComparison.Ordinal);
        Assert.DoesNotContain(RecordId, body, StringComparison.Ordinal);
    }

    private static async Task ExecuteAsync(CoverageFactory factory, string sql, Guid id, CancellationToken ct,
        Guid? actor = null)
    {
        await using SqlConnection connection = new(factory.SqlConnectionString);
        await connection.OpenAsync(ct);
        using SqlCommand command = new(sql, connection);
        command.Parameters.AddWithValue("@id", id);
        command.Parameters.AddWithValue("@tenant", Default.TenantId);
        command.Parameters.AddWithValue("@workspace", Default.WorkspaceId);
        command.Parameters.AddWithValue("@project", Default.ProjectId);
        if (actor is Guid userId)
            command.Parameters.AddWithValue("@actor", userId);
        Assert.Equal(1, await command.ExecuteNonQueryAsync(ct));
    }

    private sealed class CoverageFactory(IReadOnlyDictionary<string, string?>? settings = null) : BillingCheckoutEndToEndSqlJwtFactoryBase
    {
        protected override IReadOnlyDictionary<string, string?> GetBillingConfiguration() =>
            new Dictionary<string, string?>(settings ?? new Dictionary<string, string?>()) { ["Hosting:Role"] = "Api" };
    }
}

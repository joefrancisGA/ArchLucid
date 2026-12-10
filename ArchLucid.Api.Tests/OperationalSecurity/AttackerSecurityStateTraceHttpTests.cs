using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;

using ArchLucid.Core.Authorization;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.ProductLine;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Tenancy;
using ArchLucid.KnowledgeGraph;
using ArchLucid.Persistence.InfraEvidence;

using FluentAssertions;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

using Moq;

namespace ArchLucid.Api.Tests.OperationalSecurity;

[Collection("ArchLucidEnvMutation")]
[Trait("Suite", "Core")]
[Trait("Category", "Integration")]
public sealed class AttackerSecurityStateTraceHttpTests(JwtLocalSigningWebAppFactory factory)
    : IClassFixture<JwtLocalSigningWebAppFactory>
{
    private static readonly Guid PathId = Guid.Parse("abcdabcd-abcd-abcd-abcd-abcdabcdabcd");
    private static readonly Guid SnapshotId = Guid.Parse("bcdebcde-bcde-bcde-bcde-bcdebcdebcde");

    [Fact]
    public async Task Inventory_path_attacker_state_reads_return_ok_without_authorizing_execution()
    {
        ScopeContext scope = new()
        {
            TenantId = ScopeIds.DefaultTenant,
            WorkspaceId = ScopeIds.DefaultWorkspace,
            ProjectId = ScopeIds.DefaultProject,
        };

        Mock<ITenantRepository> tenants = new();
        tenants.Setup(item => item.GetByIdAsync(scope.TenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TenantRecord { Id = scope.TenantId, Tier = TenantTier.Standard });

        HttpInventoryPathRepository pathRepository = HttpInventoryPathRepository.Create(scope);

        using WebApplicationFactory<Program> host = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.AddSingleton(tenants.Object);
            services.AddSingleton<ISecurityEvidencePathRepository>(pathRepository);
        }));

        using HttpClient client = CreateScopedClient(factory, host, scope);

        await AssertAttackerStateEndpointAsync(
            client,
            $"v1/operational-security/paths/{PathId:D}/attacker-state-trace",
            root => root.GetProperty("transitions")[1].GetProperty("conditionKind").GetString().Should().Be("met"));

        await AssertAttackerStateEndpointAsync(
            client,
            $"v1/operational-security/paths/{PathId:D}/attacker-state-transition-evaluation",
            root => root.GetProperty("chainOutcomeKind").GetString().Should().Be("supported"));

        await AssertAttackerStateEndpointAsync(
            client,
            $"v1/operational-security/paths/{PathId:D}/attacker-state-path-feasibility",
            root =>
            {
                root.GetProperty("status").GetString().Should().Be("feasible");
                root.GetProperty("gate").GetString().Should().Be("model-supported");
            });

        await AssertAttackerStateEndpointAsync(
            client,
            $"v1/operational-security/paths/{PathId:D}/attacker-state-bounded-reachability?maxExpansions=8",
            root => root.GetProperty("searchComplete").GetBoolean().Should().BeTrue());

        await AssertAttackerStateEndpointAsync(
            client,
            $"v1/operational-security/paths/{PathId:D}/attacker-state-path-authority",
            root =>
            {
                root.GetProperty("reportingGate").GetString().Should().Be("model-supported");
                root.GetProperty("suppressAuthoritativeExposureClaims").GetBoolean().Should().BeFalse();
            });
    }

    [Fact]
    public async Task Attacker_state_trace_returns_not_found_when_path_missing()
    {
        ScopeContext scope = new()
        {
            TenantId = ScopeIds.DefaultTenant,
            WorkspaceId = ScopeIds.DefaultWorkspace,
            ProjectId = ScopeIds.DefaultProject,
        };

        Mock<ITenantRepository> tenants = new();
        tenants.Setup(item => item.GetByIdAsync(scope.TenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TenantRecord { Id = scope.TenantId, Tier = TenantTier.Standard });

        using WebApplicationFactory<Program> host = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.AddSingleton(tenants.Object);
            services.AddSingleton<ISecurityEvidencePathRepository>(new MissingPathRepository());
        }));

        using HttpClient client = CreateScopedClient(factory, host, scope);
        using HttpResponseMessage response =
            await client.GetAsync($"v1/operational-security/paths/{PathId:D}/attacker-state-trace");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    private static async Task AssertAttackerStateEndpointAsync(
        HttpClient client,
        string relativeUrl,
        Action<JsonElement> assertPayload)
    {
        using HttpResponseMessage response = await client.GetAsync(relativeUrl);
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        using JsonDocument document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        JsonElement root = document.RootElement;
        root.GetProperty("authorizesExecution").GetBoolean().Should().BeFalse();
        assertPayload(root);
    }

    private static HttpClient CreateScopedClient(
        JwtLocalSigningWebAppFactory webAppFactory,
        WebApplicationFactory<Program> host,
        ScopeContext scope)
    {
        HttpClient client = host.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            JwtLocalSigningIntegrationTestTokens.MintBearerJwt(
                webAppFactory.PrivatePemForTests,
                JwtLocalSigningWebAppFactory.JwtLocalTestIssuer,
                JwtLocalSigningWebAppFactory.JwtLocalTestAudience,
                "attacker-state reader",
                [ArchLucidRoles.Reader],
                scope.TenantId,
                scope.WorkspaceId,
                scope.ProjectId));

        client.DefaultRequestHeaders.Add(ProductLineHttpHeaderNames.Header, "security");
        client.DefaultRequestHeaders.Add("x-tenant-id", scope.TenantId.ToString("D"));
        client.DefaultRequestHeaders.Add("x-workspace-id", scope.WorkspaceId.ToString("D"));
        client.DefaultRequestHeaders.Add("x-project-id", scope.ProjectId.ToString("D"));
        return client;
    }

    private sealed class MissingPathRepository : ISecurityEvidencePathRepository
    {
        public Task<SecurityEvidencePathRecord?> TryGetByIdAsync(
            Guid tenantId,
            Guid pathId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<SecurityEvidencePathRecord?>(null);

        public Task<SecurityEvidencePathRecord?> TryGetByCanonicalHashAsync(
            Guid tenantId,
            Guid snapshotId,
            byte[] canonicalHopHashSha256,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<SecurityEvidencePathRecord?>(null);

        public Task<IReadOnlyList<SecurityEvidencePathHopRecord>> ListHopsByPathAsync(
            Guid tenantId,
            Guid pathId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<SecurityEvidencePathHopRecord>>([]);

        public Task<SecurityEvidencePathInsertResult> InsertIfNotExistsAsync(
            SecurityEvidencePathRecord pathHeader,
            IReadOnlyList<SecurityEvidencePathHopRecord> hops,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<(IReadOnlyList<SecurityEvidencePathRecord> Items, int TotalCount)> ListPagedAsync(
            Guid tenantId,
            Guid workspaceId,
            Guid projectId,
            SecurityEvidencePathListFilter filter,
            int page,
            int pageSize,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<SecurityEvidencePathRecord>> ListBySnapshotAsync(
            ProjectSnapshotScopeKey scope,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<SecurityEvidencePathWithHops>> ListSharedControlFanOutHopsBySnapshotAsync(
            ProjectSnapshotScopeKey scope,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }

    private sealed class HttpInventoryPathRepository : ISecurityEvidencePathRepository
    {
        public SecurityEvidencePathRecord StoredPath { get; private init; } = null!;

        public IReadOnlyList<SecurityEvidencePathHopRecord> StoredHops { get; private init; } = [];

        public Guid TenantId { get; private init; }

        public static HttpInventoryPathRepository Create(ScopeContext scope)
        {
            DateTime utcNow = DateTime.UtcNow;
            List<SecurityEvidencePathHopRecord> hops =
            [
                new()
                {
                    HopRowId = Guid.NewGuid(),
                    PathId = PathId,
                    TenantId = scope.TenantId,
                    HopOrdinal = 1,
                    FromNodeId = "start",
                    ToNodeId = "station",
                    EdgeType = "role-assignment",
                    ProvenanceKind = ProvenanceKind.ObservedFact,
                    HopConfidenceBand = PathConfidenceBand.Confirmed,
                    EvidenceReference = "arm:role-definition:Storage%20Blob%20Data%20Reader",
                },
                new()
                {
                    HopRowId = Guid.NewGuid(),
                    PathId = PathId,
                    TenantId = scope.TenantId,
                    HopOrdinal = 2,
                    FromNodeId = "station",
                    ToNodeId = "resource:sa",
                    EdgeType = GraphEdgeTypes.CanRead,
                    ProvenanceKind = ProvenanceKind.ObservedFact,
                    HopConfidenceBand = PathConfidenceBand.Confirmed,
                    InferenceSource = GraphEdgeInferenceSources.InventoryRbacDataPlaneMap,
                    EvidenceReference = "arm:role-definition:Storage%20Blob%20Data%20Reader",
                },
            ];

            SecurityEvidencePathRecord header = new()
            {
                PathId = PathId,
                TenantId = scope.TenantId,
                WorkspaceId = scope.WorkspaceId,
                ProjectId = scope.ProjectId,
                SnapshotId = SnapshotId,
                PathKind = PathKind.Privilege,
                PathConfidenceBand = PathConfidenceBand.Confirmed,
                CreatedUtc = utcNow,
                UpdatedUtc = utcNow,
            };

            SecurityEvidencePathGuard.ValidatedPath validated =
                SecurityEvidencePathGuard.ValidateAndMaterialize(header, hops);

            return new HttpInventoryPathRepository
            {
                TenantId = scope.TenantId,
                StoredPath = validated.Path,
                StoredHops = validated.Hops.ToList(),
            };
        }

        public Task<SecurityEvidencePathRecord?> TryGetByIdAsync(
            Guid tenantId,
            Guid pathId,
            CancellationToken cancellationToken = default)
        {
            if (pathId != PathId || tenantId != TenantId)
            {
                return Task.FromResult<SecurityEvidencePathRecord?>(null);
            }

            return Task.FromResult<SecurityEvidencePathRecord?>(StoredPath);
        }

        public Task<SecurityEvidencePathRecord?> TryGetByCanonicalHashAsync(
            Guid tenantId,
            Guid snapshotId,
            byte[] canonicalHopHashSha256,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<SecurityEvidencePathRecord?>(null);

        public Task<IReadOnlyList<SecurityEvidencePathHopRecord>> ListHopsByPathAsync(
            Guid tenantId,
            Guid pathId,
            CancellationToken cancellationToken = default)
        {
            if (pathId != PathId || tenantId != TenantId)
            {
                return Task.FromResult<IReadOnlyList<SecurityEvidencePathHopRecord>>([]);
            }

            return Task.FromResult<IReadOnlyList<SecurityEvidencePathHopRecord>>(StoredHops);
        }

        public Task<SecurityEvidencePathInsertResult> InsertIfNotExistsAsync(
            SecurityEvidencePathRecord pathHeader,
            IReadOnlyList<SecurityEvidencePathHopRecord> hops,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<(IReadOnlyList<SecurityEvidencePathRecord> Items, int TotalCount)> ListPagedAsync(
            Guid tenantId,
            Guid workspaceId,
            Guid projectId,
            SecurityEvidencePathListFilter filter,
            int page,
            int pageSize,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<SecurityEvidencePathRecord>> ListBySnapshotAsync(
            ProjectSnapshotScopeKey scope,
            CancellationToken cancellationToken = default)
        {
            if (StoredPath.SnapshotId != scope.SnapshotId
                || StoredPath.TenantId != scope.Project.TenantId
                || StoredPath.WorkspaceId != scope.Project.WorkspaceId
                || StoredPath.ProjectId != scope.Project.ProjectId)
            {
                return Task.FromResult<IReadOnlyList<SecurityEvidencePathRecord>>([]);
            }

            return Task.FromResult<IReadOnlyList<SecurityEvidencePathRecord>>([StoredPath]);
        }

        public Task<IReadOnlyList<SecurityEvidencePathWithHops>> ListSharedControlFanOutHopsBySnapshotAsync(
            ProjectSnapshotScopeKey scope,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }
}
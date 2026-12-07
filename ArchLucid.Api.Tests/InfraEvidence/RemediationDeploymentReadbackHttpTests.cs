using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

using ArchLucid.Application.InfraEvidence.RemediationInstances;
using ArchLucid.Core.Authorization;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Tenancy;
using ArchLucid.Persistence.InfraEvidence;

using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

using Moq;

namespace ArchLucid.Api.Tests.InfraEvidence;

[Collection("ArchLucidEnvMutation")]
[Trait("Suite", "Core")]
[Trait("Category", "Integration")]
public sealed class RemediationDeploymentReadbackHttpTests(JwtLocalSigningWebAppFactory factory)
    : IClassFixture<JwtLocalSigningWebAppFactory>
{
    private static readonly Guid Tenant = ScopeIds.DefaultTenant;
    private static readonly Guid Workspace = ScopeIds.DefaultWorkspace;
    private static readonly Guid Project = ScopeIds.DefaultProject;
    private static readonly ScopeContext Scope = new() { TenantId = Tenant, WorkspaceId = Workspace, ProjectId = Project };
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    [Theory]
    [InlineData(false, "stale")]
    [InlineData(true, "unknown")]
    public async Task Readback_distinguishes_new_deployment_from_partial_capture_without_rewriting_history(
        bool partial, string expected)
    {
        var fixture = new Fixture(partial);
        using var host = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(fixture.RegisterRepositories));
        using var client = host.CreateClient();
        using var response = await ReadAsync(client, fixture.InstanceId, Project, Project);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var payload = await response.Content.ReadFromJsonAsync<RemediationInstanceDetail>(JsonOptions);
        Assert.NotNull(payload);
        Assert.Equal(fixture.InstanceId, payload.Instance.InstanceId);
        Assert.Equal(RemediationInstanceStatus.Verified, payload.Instance.Status);
        Assert.Equal(fixture.VerifiedSnapshot, payload.Instance.VerificationSnapshotId);
        var proof = Assert.IsType<RemediationDeploymentProofReadback>(payload.DeploymentProof);
        Assert.Equal(expected, proof.State);
        Assert.Equal(Fixture.VerifiedDigest, proof.VerifiedArtifactSha256);
        Assert.Equal(partial ? null : Fixture.NewDigest, proof.ObservedArtifactSha256);
        Assert.Equal(partial ? null : fixture.NewCaptureUtc, proof.ObservedUtc);
        fixture.Instances.VerifyAll();
        fixture.Instances.VerifyNoOtherCalls();
        fixture.Inventory.VerifyAll();
        fixture.Inventory.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task No_project_header_override_or_foreign_project_can_read_the_deployment_proof()
    {
        var fixture = new Fixture(partial: false);
        Guid foreignProject = Guid.NewGuid();
        var foreignScope = ProjectScopeKey.Create(Tenant, Workspace, foreignProject);
        fixture.Instances.Setup(r => r.TryGetByIdInScopeAsync(foreignScope, fixture.InstanceId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((RemediationInstanceRecord?)null);
        using var host = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(fixture.RegisterRepositories));
        using var client = host.CreateClient();

        using var anonymous = await client.GetAsync(Route(fixture.InstanceId));
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        using var conflictingScope = await ReadAsync(client, fixture.InstanceId, foreignProject, Project);
        Assert.Equal(HttpStatusCode.Forbidden, conflictingScope.StatusCode);
        fixture.Instances.VerifyNoOtherCalls();

        using var foreign = await ReadAsync(client, fixture.InstanceId, foreignProject, foreignProject);
        Assert.Equal(HttpStatusCode.NotFound, foreign.StatusCode);
        var body = await foreign.Content.ReadAsStringAsync();
        Assert.DoesNotContain(Fixture.VerifiedDigest, body);
        Assert.DoesNotContain(Fixture.NewDigest, body);
        fixture.Instances.Verify(r => r.TryGetByIdInScopeAsync(foreignScope, fixture.InstanceId, It.IsAny<CancellationToken>()),
            Times.Once);
        fixture.Instances.VerifyNoOtherCalls();
        fixture.Inventory.VerifyNoOtherCalls();
    }

    private async Task<HttpResponseMessage> ReadAsync(HttpClient client, Guid instanceId, Guid tokenProject, Guid headerProject)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, Route(instanceId));
        string token = JwtLocalSigningIntegrationTestTokens.MintBearerJwt(factory.PrivatePemForTests,
            JwtLocalSigningWebAppFactory.JwtLocalTestIssuer, JwtLocalSigningWebAppFactory.JwtLocalTestAudience,
            "Deployment readback reader", [ArchLucidRoles.Reader], Tenant, Workspace, tokenProject);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Headers.Add("x-tenant-id", Tenant.ToString("D"));
        request.Headers.Add("x-workspace-id", Workspace.ToString("D"));
        request.Headers.Add("x-project-id", headerProject.ToString("D"));
        return await client.SendAsync(request);
    }

    private static string Route(Guid instanceId) => $"/v1/infra-evidence/remediation-instances/{instanceId:D}";

    private sealed class Fixture
    {
        private const string Subscription = "fnd144-fixture-subscription";
        internal static readonly string VerifiedDigest = new('a', 64);
        internal static readonly string NewDigest = new('b', 64);
        internal Guid InstanceId { get; } = Guid.NewGuid();
        internal Guid VerifiedSnapshot { get; } = Guid.NewGuid();
        internal DateTime NewCaptureUtc { get; } = new(2026, 12, 1, 2, 0, 0, DateTimeKind.Utc);
        internal Mock<IProjectScopedRemediationInstanceRepository> Instances { get; } = new(MockBehavior.Strict);
        internal Mock<IAzureInventorySnapshotRepository> Inventory { get; } = new(MockBehavior.Strict);

        internal Fixture(bool partial)
        {
            var project = Scope.ToProjectScopeKey();
            Guid latest = Guid.NewGuid(), resource = Guid.NewGuid(), row = Guid.NewGuid();
            var instance = new RemediationInstanceRecord
            {
                InstanceId = InstanceId,
                TenantId = Tenant,
                WorkspaceId = Workspace,
                ProjectId = Project,
                FindingId = Guid.NewGuid(),
                CloudResourceId = resource,
                Status = RemediationInstanceStatus.Verified,
                VerificationSnapshotId = VerifiedSnapshot,
                VerificationResultJson = JsonSerializer.Serialize(new
                {
                    passed = true, verificationSnapshotId = VerifiedSnapshot, verifiedDeploymentArtifactSha256 = VerifiedDigest,
                }),
            };
            Instances.Setup(r => r.TryGetByIdInScopeAsync(project, InstanceId, It.IsAny<CancellationToken>())).ReturnsAsync(instance);
            Instances.Setup(r => r.ListEvidenceByInstanceInScopeAsync(project, InstanceId, It.IsAny<CancellationToken>())).ReturnsAsync([]);
            Inventory.Setup(r => r.TryGetBySnapshotIdAsync(It.Is<ScopeContext>(s => Matches(s)),
                VerifiedSnapshot, It.IsAny<CancellationToken>()))
                .ReturnsAsync(Header(VerifiedSnapshot, NewCaptureUtc.AddHours(-1), AzureInventoryCaptureStatus.Succeeded));
            Inventory.Setup(r => r.ListSnapshotsAsync(It.Is<ScopeContext>(s => Matches(s)), 1, 2, Subscription,
                It.IsAny<CancellationToken>()))
                .ReturnsAsync((new AzureInventorySnapshotRecord[] { Header(latest, NewCaptureUtc,
                    partial ? AzureInventoryCaptureStatus.Partial : AzureInventoryCaptureStatus.Succeeded) }, 1));
            if (partial)
                return;

            Inventory.Setup(r => r.ListResourcesAndPropertiesByCloudResourceIdsAsync(
                    It.Is<ScopeContext>(s => Matches(s)), latest, It.Is<IReadOnlyList<Guid>>(ids => ids.Count == 1 && ids[0] == resource),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync((new AzureInventoryResourceRecord[] { new()
                {
                    TenantId = Tenant, SnapshotId = latest, CloudResourceId = resource, ResourceRowId = row, SubscriptionId = Subscription,
                } }, new AzureInventoryResourcePropertyReadModel[] { new()
                {
                    ResourceRowId = row, PropertyKey = AdvisoryRemediationEvidence.ObservedDeployedArtifactProperty, PropertyValue = NewDigest,
                } }));
        }

        internal void RegisterRepositories(IServiceCollection services)
        {
            var tenants = new Mock<ITenantRepository>();
            tenants.Setup(r => r.GetByIdAsync(Tenant, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new TenantRecord { Id = Tenant, Tier = TenantTier.Standard });
            services.AddSingleton(tenants.Object);
            services.AddSingleton(Instances.Object);
            services.AddSingleton(Inventory.Object);
        }

        private static bool Matches(ScopeContext s) =>
            s.TenantId == Tenant && s.WorkspaceId == Workspace && s.ProjectId == Project;

        private static AzureInventorySnapshotRecord Header(Guid snapshot, DateTime captured, AzureInventoryCaptureStatus status) => new()
        {
            TenantId = Tenant, WorkspaceId = Workspace, ProjectId = Project, SnapshotId = snapshot,
            SubscriptionId = Subscription, CapturedUtc = captured, CaptureStatus = status,
        };
    }
}

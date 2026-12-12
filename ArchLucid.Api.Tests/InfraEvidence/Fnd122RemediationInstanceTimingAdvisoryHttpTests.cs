using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

using ArchLucid.Api.Security;
using ArchLucid.Application.InfraEvidence.RemediationInstances;
using ArchLucid.Core.Authorization;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Tenancy;
using ArchLucid.Persistence.InfraEvidence;

using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Mvc.Testing;

using Moq;

namespace ArchLucid.Api.Tests.InfraEvidence;

[Collection("ArchLucidEnvMutation")]
[Trait("Suite", "Core")]
[Trait("Category", "Integration")]
public sealed partial class Fnd122RemediationInstanceTimingAdvisoryHttpTests(JwtLocalSigningWebAppFactory factory)
    : IClassFixture<JwtLocalSigningWebAppFactory>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };
    private static readonly DateTimeOffset Now = new(2026, 12, 3, 22, 0, 0, TimeSpan.Zero);
    private static readonly Guid Tenant = ScopeIds.DefaultTenant;
    private static readonly Guid Workspace = ScopeIds.DefaultWorkspace;
    private static readonly Guid Project = ScopeIds.DefaultProject;

    [Fact]
    public async Task Mounted_instance_detail_projects_signed_rehearsal_readiness()
    {
        using SpoolFixture spool = new(Project);
        using WebApplicationFactory<ArchLucid.Api.Program> host = CreateHost(spool, Now);
        spool.Publish(await spool.RehearseAsync());

        using var response = await ReadDetailAsync(factory, host, spool.InstanceId, Project);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var detail = await response.Content.ReadFromJsonAsync<RemediationInstanceDetail>(JsonOptions);
        Assert.NotNull(detail);
        Assert.NotNull(detail.TimingAdvisory);
        Assert.True(detail.TimingAdvisory.TimingAndRollbackReady);
        Assert.Equal("Current", detail.TimingAdvisory.Rollback);
        Assert.Equal(spool.Recommendation, detail.TimingAdvisory.Recommendation);
    }

    [Fact]
    public async Task Mounted_expired_rehearsal_withholds_timing_readiness_on_instance_detail()
    {
        using SpoolFixture spool = new(Project);
        var rehearsal = await spool.RehearseAsync();
        spool.Publish(rehearsal);
        using WebApplicationFactory<ArchLucid.Api.Program> host = CreateHost(spool, rehearsal.ExpiresAt.AddTicks(1));

        using var response = await ReadDetailAsync(factory, host, spool.InstanceId, Project);
        var detail = await response.Content.ReadFromJsonAsync<RemediationInstanceDetail>(JsonOptions);
        Assert.NotNull(detail?.TimingAdvisory);
        Assert.False(detail.TimingAdvisory.TimingAndRollbackReady);
        Assert.Equal("Expired", detail.TimingAdvisory.Rollback);
        Assert.Equal(spool.Recommendation, detail.TimingAdvisory.Recommendation);
    }

    [Fact]
    public async Task Borrowed_instance_rehearsal_file_does_not_establish_readiness()
    {
        using SpoolFixture home = new(Project);
        using SpoolFixture foreignInstance = new(Project);
        foreignInstance.Publish(await foreignInstance.RehearseAsync());
        using WebApplicationFactory<ArchLucid.Api.Program> host = CreateHost(home, Now);

        using var response = await ReadDetailAsync(factory, host, home.InstanceId, Project);
        var detail = await response.Content.ReadFromJsonAsync<RemediationInstanceDetail>(JsonOptions);
        Assert.NotNull(detail?.TimingAdvisory);
        Assert.False(detail.TimingAdvisory.TimingAndRollbackReady);
        Assert.Equal("Unverified", detail.TimingAdvisory.Rollback);
    }

    [Fact]
    public async Task Foreign_project_rehearsal_file_does_not_establish_readiness()
    {
        using SpoolFixture home = new(Project);
        using SpoolFixture foreign = new(Guid.NewGuid());
        foreign.Publish(await foreign.RehearseAsync());
        using WebApplicationFactory<ArchLucid.Api.Program> host = CreateHost(home, Now);

        using var response = await ReadDetailAsync(factory, host, home.InstanceId, Project);
        var detail = await response.Content.ReadFromJsonAsync<RemediationInstanceDetail>(JsonOptions);
        Assert.NotNull(detail?.TimingAdvisory);
        Assert.False(detail.TimingAdvisory.TimingAndRollbackReady);
        Assert.Equal("Unverified", detail.TimingAdvisory.Rollback);
    }

    private WebApplicationFactory<ArchLucid.Api.Program> CreateHost(SpoolFixture spool, DateTimeOffset utcNow)
    {
        var clock = new TestClock(utcNow);
        var fixture = new InstanceFixture(spool.InstanceId, spool.TargetId, spool.PatternVersionId, spool.Recommendation);
        return factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((_, config) => config.AddConfiguration(spool.Configuration));
            builder.ConfigureTestServices(services =>
            {
                services.AddSingleton<TimeProvider>(clock);
                fixture.RegisterRepositories(services);
            });
        });
    }

    private async Task<HttpResponseMessage> ReadDetailAsync(
        JwtLocalSigningWebAppFactory signingFactory,
        WebApplicationFactory<ArchLucid.Api.Program> host,
        Guid instanceId,
        Guid headerProject, Guid? delegatedObjectId = null)
    {
        using var client = host.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, Route(instanceId));
        string token = JwtLocalSigningIntegrationTestTokens.MintBearerJwt(signingFactory.PrivatePemForTests,
            JwtLocalSigningWebAppFactory.JwtLocalTestIssuer, JwtLocalSigningWebAppFactory.JwtLocalTestAudience,
            "Timing advisory reader", [ArchLucidRoles.Reader], Tenant, Workspace, headerProject, delegatedObjectId,
            delegated: delegatedObjectId is not null);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Headers.Add("x-tenant-id", Tenant.ToString("D"));
        request.Headers.Add("x-workspace-id", Workspace.ToString("D"));
        request.Headers.Add("x-project-id", headerProject.ToString("D"));
        return await client.SendAsync(request);
    }

    private static string Route(Guid instanceId) => $"/v1/infra-evidence/remediation-instances/{instanceId:D}";

    private sealed class InstanceFixture(Guid instanceId, Guid targetId, Guid patternVersionId, string recommendation)
    {
        internal void RegisterRepositories(IServiceCollection services)
        {
            var tenants = new Mock<ITenantRepository>();
            tenants.Setup(r => r.GetByIdAsync(Tenant, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new TenantRecord { Id = Tenant, Tier = TenantTier.Standard });
            var instances = new Mock<IProjectScopedRemediationInstanceRepository>();
            var project = ProjectScopeKey.Create(Tenant, Workspace, Project);
            var instance = new RemediationInstanceRecord
            {
                InstanceId = instanceId,
                TenantId = Tenant,
                WorkspaceId = Workspace,
                ProjectId = Project,
                FindingId = Guid.NewGuid(),
                CloudResourceId = targetId,
                PatternVersionId = patternVersionId,
                PatternId = Guid.NewGuid(),
                PatternKey = "fnd122.fixture",
                Status = RemediationInstanceStatus.PreflightPassed,
                PathNarrativeJson = RemediationPathNarrativeJson.Serialize(new() { RecommendedChange = recommendation }),
            };
            instances.Setup(r => r.TryGetByIdInScopeAsync(project, instanceId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(instance);
            instances.Setup(r => r.ListEvidenceByInstanceInScopeAsync(project, instanceId, It.IsAny<CancellationToken>()))
                .ReturnsAsync([]);
            services.AddSingleton(tenants.Object);
            services.AddSingleton(instances.Object);
        }
    }

    private sealed class SpoolFixture : IDisposable
    {
        private readonly DirectoryInfo root = Directory.CreateTempSubdirectory("fnd122-timing-spool-");
        private readonly ECDsa signer = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        private readonly Guid projectId;
        private readonly string receiptPath;

        internal Guid InstanceId { get; } = Guid.NewGuid();
        internal Guid TargetId { get; } = Guid.NewGuid();
        internal Guid PatternVersionId { get; } = Guid.NewGuid();
        internal string Recommendation { get; } = "Apply the reviewed change in the approved window.";
        internal IConfiguration Configuration { get; }

        internal SpoolFixture(Guid projectId)
        {
            this.projectId = projectId;
            string scopeKey = $"Scopes:{Tenant:N}:{Workspace:N}:{projectId:N}";
            string section = SignedRemediationTimingAdvisoryReader.Section;
            Configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            {
                [section + ":Enabled"] = "true",
                [section + ":SpoolRoot"] = root.FullName,
                [section + ":" + scopeKey + ":Enabled"] = "true",
                [section + ":" + scopeKey + ":KeyId"] = "fnd122-mounted",
                [section + ":" + scopeKey + ":PublicKeyBase64"] = Convert.ToBase64String(signer.ExportSubjectPublicKeyInfo()),
            }).Build();
            string directory = Path.Combine(root.FullName, Tenant.ToString("N"), Workspace.ToString("N"), projectId.ToString("N"));
            Directory.CreateDirectory(directory);
            receiptPath = Path.Combine(directory, InstanceId.ToString("N") + SignedRemediationTimingAdvisoryReader.FileSuffix);
        }

        internal async Task<RemediationRollbackRehearsal> RehearseAsync()
        {
            string resource = Path.Combine(root.FullName, "disposable-setting.txt");
            await File.WriteAllBytesAsync(resource, Encoding.UTF8.GetBytes("baseline"));
            byte[] original = await File.ReadAllBytesAsync(resource);
            string baseline = Digest(original);
            await File.WriteAllBytesAsync(resource, Encoding.UTF8.GetBytes("candidate"));
            string changed = Digest(await File.ReadAllBytesAsync(resource));
            await File.WriteAllBytesAsync(resource, original);
            string restored = Digest(await File.ReadAllBytesAsync(resource));
            return new(SignedRemediationTimingAdvisoryReader.Purpose, 1, Tenant, Workspace, projectId, InstanceId,
                TargetId, PatternVersionId, Guid.NewGuid(), Now.AddMinutes(-1), Now.AddMinutes(-2), Now.AddMinutes(5),
                baseline, changed, restored, new(Guid.NewGuid(), Now.AddMinutes(-1), Now.AddHours(1)));
        }

        internal void Publish(RemediationRollbackRehearsal rehearsal)
        {
            byte[] payload = JsonSerializer.SerializeToUtf8Bytes(rehearsal);
            byte[] signature = signer.SignData(payload, HashAlgorithmName.SHA256, DSASignatureFormat.IeeeP1363FixedFieldConcatenation);
            File.WriteAllBytes(receiptPath, JsonSerializer.SerializeToUtf8Bytes(
                new OperationalRouteEvidenceEnvelope("fnd122-mounted", payload, signature)));
        }

        private static string Digest(byte[] bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));

        public void Dispose()
        {
            signer.Dispose();
            root.Delete(recursive: true);
        }
    }

    private sealed class TestClock(DateTimeOffset utcNow) : TimeProvider
    {
        internal DateTimeOffset UtcNow { get; set; } = utcNow;
        public override DateTimeOffset GetUtcNow() => UtcNow;
    }
}
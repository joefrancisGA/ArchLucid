using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Json;

using ArchLucid.Api.Security;
using ArchLucid.Application.InfraEvidence.RemediationMetrics;
using ArchLucid.Application.InfraEvidence.RemediationWaves;
using ArchLucid.Core.Authorization;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Tenancy;
using ArchLucid.Persistence.InfraEvidence;
using ArchLucid.Persistence.Tenancy;

using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

using Moq;

namespace ArchLucid.Api.Tests.InfraEvidence;

[Collection("ArchLucidEnvMutation")]
[Trait("Suite", "Core")]
[Trait("Category", "Integration")]
public sealed class RemediationSecondOrderWorkbenchHttpTests(JwtLocalSigningWebAppFactory factory)
    : IClassFixture<JwtLocalSigningWebAppFactory>
{
    private static readonly ProjectScopeKey Project = ProjectScopeKey.Create(
        ScopeIds.DefaultTenant, ScopeIds.DefaultWorkspace, ScopeIds.DefaultProject);
    private static readonly Guid IssuerTenant = Guid.NewGuid();
    private const string Route = "/v1/infra-evidence/remediation-factory/summary";

    [Fact]
    public async Task Mounted_workbench_surfaces_blocked_second_order_advisory()
    {
        var root = Directory.CreateTempSubdirectory("fnd149-mounted-second-order-");
        using ECDsa signer = ECDsa.Create(ECCurve.NamedCurves.nistP256);

        try
        {
            Guid reviewer = Guid.NewGuid();
            const string section = SignedReviewedSecondOrderPlanningSource.Section;
            string scopeSection = $"{section}:Scopes:{Project.TenantId:N}:{Project.WorkspaceId:N}:{Project.ProjectId:N}";
            Dictionary<string, string?> settings = new()
            {
                [section + ":Enabled"] = "true",
                [section + ":SpoolRoot"] = root.FullName,
                [scopeSection + ":Enabled"] = "true",
                [scopeSection + ":KeyId"] = "http-fixture",
                [scopeSection + ":PublicKeyBase64"] = Convert.ToBase64String(signer.ExportSubjectPublicKeyInfo()),
            };
            string folder = Path.Combine(root.FullName, Project.TenantId.ToString("N"),
                Project.WorkspaceId.ToString("N"), Project.ProjectId.ToString("N"));
            Directory.CreateDirectory(folder);
            string evidenceFile = Path.Combine(folder, Project.ProjectId.ToString("N") + SignedReviewedSecondOrderPlanningSource.Suffix);
            DateTimeOffset now = DateTimeOffset.FromUnixTimeSeconds(DateTimeOffset.UtcNow.ToUnixTimeSeconds());
            Publish(now, reviewer, evidenceFile);

            using var host = factory.WithWebHostBuilder(builder =>
            {
                builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(settings));
                builder.ConfigureTestServices(RegisterDependencies);
            });
            using HttpClient client = host.CreateClient();

            JsonElement advisory = await ReadSecondOrderAsync(client, reviewer);

            Assert.Equal("blocked", advisory.GetProperty("verdict").GetString());
            Assert.True(advisory.GetProperty("blocksApproval").GetBoolean());
            Assert.False(advisory.GetProperty("authorizesExecution").GetBoolean());
        }
        finally
        {
            root.Delete(recursive: true);
        }

        void Publish(DateTimeOffset now, Guid reviewer, string evidenceFile)
        {
            string actor = $"jwt:{IssuerTenant:D}:{reviewer:D}";
            SignedReviewedSecondOrderPlanningSource.WireReview wire = new(
                Project.TenantId,
                Project.WorkspaceId,
                Project.ProjectId,
                Guid.NewGuid(),
                Nodes(),
                Nodes(),
                new(["checkout", "shipping"], 0, true, true, true),
                [new(["shared-power"])]);
            SignedReviewedSecondOrderPlanningSource.Attestation attestation = new(
                SignedReviewedSecondOrderPlanningSource.Purpose,
                1,
                now.AddMinutes(-1),
                [actor],
                new(now.AddMinutes(10), wire));
            byte[] payload = JsonSerializer.SerializeToUtf8Bytes(attestation, SignedReviewedOperationalPlanSource.Wire);
            byte[] signature = signer.SignData(payload, HashAlgorithmName.SHA256, DSASignatureFormat.IeeeP1363FixedFieldConcatenation);
            File.WriteAllBytes(evidenceFile,
                JsonSerializer.SerializeToUtf8Bytes(new OperationalRouteEvidenceEnvelope("http-fixture", payload, signature)));
        }

        static SignedReviewedSecondOrderPlanningSource.WireScenario Nodes() => new(
            [
                new("shared-power", "available", false, []),
                new("replica-a", "available", false, [["shared-power"]]),
                new("replica-b", "available", false, [["shared-power"]]),
                new("checkout", "available", true, [["replica-a", "replica-b"]]),
                new("shipping", "available", true, [["replica-b", "replica-a"]]),
            ],
            [],
            true);
    }

    private static void RegisterDependencies(IServiceCollection services)
    {
        Mock<ITenantRepository> tenants = new();
        tenants.Setup(repository => repository.GetByIdAsync(Project.TenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TenantRecord { Id = Project.TenantId, Tier = TenantTier.Standard });
        Mock<IRemediationFactoryMetricsService> metrics = new();
        metrics.Setup(service => service.GetMetricsAsync(It.IsAny<ScopeContext>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RemediationFactoryMetrics());
        Mock<IProjectScopedRemediationInstanceRepository> instances = new();
        instances.Setup(repository => repository.CountOpenInstancesByStatusInScopeAsync(Project, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<string, int>());
        Mock<IRemediationWaveService> waves = new();
        waves.Setup(service => service.ListWavesAsync(It.IsAny<ScopeContext>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        waves.Setup(service => service.GetMemberCountsByScopeAsync(It.IsAny<ScopeContext>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, int>());
        services.AddSingleton(tenants.Object);
        services.AddSingleton(metrics.Object);
        services.AddSingleton(instances.Object);
        services.AddSingleton(waves.Object);
    }

    private async Task<JsonElement> ReadSecondOrderAsync(HttpClient client, Guid actor)
    {
        using RSA signer = RSA.Create();
        signer.ImportFromPem(factory.PrivatePemForTests);
        Claim[] claims =
        [
            new("sub", $"fnd149-fixture-{actor:D}"), new("oid", actor.ToString("D")), new("tid", IssuerTenant.ToString("D")),
            new("scp", "user_impersonation"), new("roles", ArchLucidRoles.Reader), new("name", "Second-order fixture"),
            new("tenant_id", Project.TenantId.ToString("D")), new("workspace_id", Project.WorkspaceId.ToString("D")),
            new("project_id", Project.ProjectId.ToString("D")),
        ];
        JwtSecurityToken token = new(JwtLocalSigningWebAppFactory.JwtLocalTestIssuer,
            JwtLocalSigningWebAppFactory.JwtLocalTestAudience, claims, DateTime.UtcNow.AddMinutes(-2),
            DateTime.UtcNow.AddMinutes(20), new SigningCredentials(new RsaSecurityKey(signer.ExportParameters(true)),
                SecurityAlgorithms.RsaSha256));
        using HttpRequestMessage request = new(HttpMethod.Get, Route);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", new JwtSecurityTokenHandler().WriteToken(token));
        request.Headers.Add("x-tenant-id", Project.TenantId.ToString("D"));
        request.Headers.Add("x-workspace-id", Project.WorkspaceId.ToString("D"));
        request.Headers.Add("x-project-id", Project.ProjectId.ToString("D"));
        using HttpResponseMessage response = await client.SendAsync(request);
        string content = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.OK, $"Expected summary 200, received {(int)response.StatusCode}: {content}");
        using JsonDocument body = JsonDocument.Parse(content);
        return body.RootElement.GetProperty("secondOrderPlanningAdvisory").Clone();
    }
}
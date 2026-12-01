using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

using ArchLucid.Application.InfraEvidence;
using ArchLucid.Application.InfraEvidence.Mermaid;
using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.Authorization;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.ProductLine;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Tenancy;

using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

using Moq;

using Xunit.Abstractions;

namespace ArchLucid.Api.Tests.OperationalSecurity;

[Collection("ArchLucidEnvMutation")]
[Trait("Suite", "Core")]
[Trait("Category", "Integration")]
public sealed class SecureNowPublicIpAssessmentHttpTests(JwtLocalSigningWebAppFactory factory, ITestOutputHelper output)
    : IClassFixture<JwtLocalSigningWebAppFactory>
{
    private const string AssessmentNotFoundDetail = "The public IP assessment was not found.";
    private const string DiagramNotFoundDetail = "The architecture diagram was not found.";

    [Fact]
    public async Task Explicit_free_grant_allows_only_the_SecureNow_read_and_does_not_unlock_premium_paths()
    {
        ScopeContext scope = new()
        {
            TenantId = ScopeIds.DefaultTenant,
            WorkspaceId = ScopeIds.DefaultWorkspace,
            ProjectId = ScopeIds.DefaultProject,
        };
        ScopeContext otherTenant = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = scope.WorkspaceId,
            ProjectId = scope.ProjectId,
        };
        ScopeContext otherWorkspace = new()
        {
            TenantId = scope.TenantId,
            WorkspaceId = Guid.NewGuid(),
            ProjectId = scope.ProjectId,
        };
        ScopeContext otherProject = new()
        {
            TenantId = scope.TenantId,
            WorkspaceId = scope.WorkspaceId,
            ProjectId = Guid.NewGuid(),
        };
        Guid snapshotId = Guid.NewGuid();
        Guid missingSnapshotId = Guid.NewGuid();
        string url = $"/v1/securenow/free/public-ip-assessment/{snapshotId:D}";
        string diagramUrl = $"/v1/securenow/free/architecture-diagram/{snapshotId:D}";
        var diagrams = new Mock<IInfraEvidenceSnapshotMermaidService>(MockBehavior.Strict);
        diagrams.Setup(r => r.TryGetMermaidAsync(It.Is<ScopeContext>(s =>
                s.TenantId == scope.TenantId && s.WorkspaceId == scope.WorkspaceId && s.ProjectId == scope.ProjectId),
            snapshotId, "full", null, null, false, null, It.IsAny<CancellationToken>(), false, false, false, false, false))
            .ReturnsAsync(new InfraEvidenceMermaidServiceResult<InfraEvidenceMermaidRenderResponse>
            {
                Succeeded = true,
                Value = new InfraEvidenceMermaidRenderResponse
                {
                    SnapshotId = snapshotId, Mode = "full", Mermaid = "flowchart LR\nweb --> storage",
                },
            });
        diagrams.Setup(r => r.TryGetMermaidAsync(It.Is<ScopeContext>(s =>
                s.TenantId == scope.TenantId && s.WorkspaceId == scope.WorkspaceId && s.ProjectId == scope.ProjectId),
            missingSnapshotId, "full", null, null, false, null, It.IsAny<CancellationToken>(), false, false, false, false, false))
            .ReturnsAsync(new InfraEvidenceMermaidServiceResult<InfraEvidenceMermaidRenderResponse> { IsNotFound = true });
        Mock<IPublicIpAssessmentQueryService> assessments = new(MockBehavior.Strict);
        assessments.Setup(r => r.TryGetAsync(It.Is<ScopeContext>(s =>
                s.TenantId == scope.TenantId && s.WorkspaceId == scope.WorkspaceId && s.ProjectId == scope.ProjectId),
                snapshotId, 1, 50, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PublicIpAssessmentResponse(snapshotId, null, "Partial", true, "notAssessed", 1, 50, 0, []));
        assessments.Setup(r => r.TryGetAsync(It.Is<ScopeContext>(s =>
                s.TenantId == scope.TenantId && s.WorkspaceId == scope.WorkspaceId && s.ProjectId == scope.ProjectId),
                missingSnapshotId, 1, 50, It.IsAny<CancellationToken>()))
            .ReturnsAsync((PublicIpAssessmentResponse?)null);
        Mock<ITenantRepository> tenants = new();
        tenants.Setup(r => r.GetByIdAsync(scope.TenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TenantRecord { Id = scope.TenantId, Tier = TenantTier.Free });
        tenants.Setup(r => r.GetByIdAsync(otherTenant.TenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TenantRecord { Id = otherTenant.TenantId, Tier = TenantTier.Free });

        bool grantActive = true;
        using var host = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.AddSingleton(assessments.Object);
            services.AddSingleton(diagrams.Object);
            services.AddSingleton(tenants.Object);
            services.PostConfigure<ProductLineDeploymentOptions>(o => o.Deployment = "both");
            services.PostConfigure<SecureNowFreePublicIpAssessmentOptions>(o =>
            {
                o.Enabled = true;
                o.EnableFullArchitectureDiagram = true;
                o.AllowedScopes = grantActive ? [scope] : [];
            });
        }));
        FocusedBoundaryTestEvidence.Stage(output, "host-start");
        using HttpClient client = host.CreateClient();

        string MintReaderToken(ScopeContext requestScope) =>
            JwtLocalSigningIntegrationTestTokens.MintBearerJwt(factory.PrivatePemForTests,
                JwtLocalSigningWebAppFactory.JwtLocalTestIssuer, JwtLocalSigningWebAppFactory.JwtLocalTestAudience,
                "SecureNow free reader", [ArchLucidRoles.Reader], requestScope.TenantId, requestScope.WorkspaceId, requestScope.ProjectId);
        string grantedToken = MintReaderToken(scope);

        async Task<HttpResponseMessage> ReadAsync(string stage, string path, string product, ScopeContext requestScope,
            HttpStatusCode expected, HttpMethod? method = null)
        {
            FocusedBoundaryTestEvidence.Stage(output, stage);
            string token = ReferenceEquals(requestScope, scope) ? grantedToken : MintReaderToken(requestScope);
            using HttpRequestMessage request = new(method ?? HttpMethod.Get, path);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            request.Headers.Add(ProductLineHttpHeaderNames.Header, product);
            request.Headers.Add("x-tenant-id", requestScope.TenantId.ToString("D"));
            request.Headers.Add("x-workspace-id", requestScope.WorkspaceId.ToString("D"));
            request.Headers.Add("x-project-id", requestScope.ProjectId.ToString("D"));
            HttpResponseMessage response = await client.SendAsync(request);
            try
            {
                FocusedBoundaryTestEvidence.ExpectStatus(output, stage, expected, response);
                return response;
            }
            catch
            {
                response.Dispose();
                throw;
            }
        }

        using HttpResponseMessage granted = await ReadAsync("assessment-granted", url, "security", scope, HttpStatusCode.OK);
        FocusedBoundaryTestEvidence.Stage(output, "assessment-payload");
        Assert.True(granted.Headers.CacheControl?.NoStore);
        PublicIpAssessmentResponse? result = await granted.Content.ReadFromJsonAsync<PublicIpAssessmentResponse>();
        Assert.NotNull(result);
        Assert.Equal(snapshotId, result.SnapshotId);
        Assert.Equal("notAssessed", result.ObservedReachability);

        using HttpResponseMessage diagram = await ReadAsync("diagram-granted", diagramUrl, "security", scope, HttpStatusCode.OK);
        FocusedBoundaryTestEvidence.Stage(output, "diagram-download");
        Assert.True(diagram.Headers.CacheControl?.NoStore);
        Assert.Equal("text/x-mermaid", diagram.Content.Headers.ContentType?.MediaType);
        Assert.Contains("flowchart LR\nweb --> storage", await diagram.Content.ReadAsStringAsync());
        Assert.Contains("absence of risk", await diagram.Content.ReadAsStringAsync());
        using HttpResponseMessage otherMode = await ReadAsync(
            "diagram-invalid-mode", diagramUrl + "?mode=network", "security", scope, HttpStatusCode.BadRequest);

        await AssertNotFoundAsync("assessment-wrong-product", url, "architecture", scope, AssessmentNotFoundDetail);
        await AssertNotFoundAsync("diagram-wrong-product", diagramUrl, "architecture", scope, DiagramNotFoundDetail);

        foreach ((string boundary, ScopeContext deniedScope) in new[]
                 {
                     ("foreign-tenant", otherTenant), ("foreign-workspace", otherWorkspace), ("foreign-project", otherProject),
                 })
        {
            await AssertNotFoundAsync($"assessment-{boundary}", url, "security", deniedScope, AssessmentNotFoundDetail);
            await AssertNotFoundAsync($"diagram-{boundary}", diagramUrl, "security", deniedScope, DiagramNotFoundDetail);
        }

        await AssertNotFoundAsync("assessment-ungranted-invalid-page", $"{url}?page=0", "security", otherProject,
            AssessmentNotFoundDetail);
        using HttpResponseMessage grantedInvalidPage = await ReadAsync(
            "assessment-granted-invalid-page", $"{url}?page=0", "security", scope, HttpStatusCode.BadRequest);
        // A scoped missing snapshot must receive the same generic problem as a denied one on each route.
        await AssertNotFoundAsync("assessment-missing", $"/v1/securenow/free/public-ip-assessment/{missingSnapshotId:D}",
            "security", scope, AssessmentNotFoundDetail);
        await AssertNotFoundAsync("diagram-missing", $"/v1/securenow/free/architecture-diagram/{missingSnapshotId:D}",
            "security", scope, DiagramNotFoundDetail);
        using HttpResponseMessage paidDiagram = await ReadAsync("premium-specialized-diagram",
            $"/v1/infra-evidence/snapshots/{snapshotId:D}/mermaid?mode=network", "security", scope, HttpStatusCode.Forbidden);
        using HttpResponseMessage premium = await ReadAsync("premium-report",
            $"/v1/operational-security/paths/report?snapshotId={snapshotId:D}", "security", scope, HttpStatusCode.Forbidden);
        using HttpResponseMessage remediation = await ReadAsync("premium-remediation",
            $"/v1/infra-evidence/remediation-instances/{snapshotId:D}/execute", "security", scope, HttpStatusCode.Forbidden,
            HttpMethod.Post);

        // Only the grant changes. The client, token, scope and protected resources are the same.
        grantActive = false;
        await AssertNotFoundAsync("assessment-revoked", url, "security", scope, AssessmentNotFoundDetail);
        await AssertNotFoundAsync("diagram-revoked", diagramUrl, "security", scope, DiagramNotFoundDetail);

        FocusedBoundaryTestEvidence.Stage(output, "no-extra-evidence-reads");
        assessments.Verify(r => r.TryGetAsync(It.IsAny<ScopeContext>(), snapshotId, 1, 50, It.IsAny<CancellationToken>()), Times.Once);
        assessments.Verify(r => r.TryGetAsync(It.IsAny<ScopeContext>(), missingSnapshotId, 1, 50, It.IsAny<CancellationToken>()), Times.Once);
        assessments.VerifyNoOtherCalls();
        diagrams.Verify(r => r.TryGetMermaidAsync(It.IsAny<ScopeContext>(), snapshotId, "full", null, null, false,
            null, It.IsAny<CancellationToken>(), false, false, false, false, false), Times.Once);
        diagrams.Verify(r => r.TryGetMermaidAsync(It.IsAny<ScopeContext>(), missingSnapshotId, "full", null, null, false,
            null, It.IsAny<CancellationToken>(), false, false, false, false, false), Times.Once);
        diagrams.VerifyNoOtherCalls();

        async Task AssertNotFoundAsync(string stage, string path, string product, ScopeContext requestScope, string expectedDetail)
        {
            using HttpResponseMessage response = await ReadAsync(stage, path, product, requestScope, HttpStatusCode.NotFound);
            FocusedBoundaryTestEvidence.Stage(output, $"{stage}-problem");
            Assert.True(response.Headers.CacheControl?.NoStore);
            Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
            Microsoft.AspNetCore.Mvc.ProblemDetails? problem =
                await response.Content.ReadFromJsonAsync<Microsoft.AspNetCore.Mvc.ProblemDetails>();
            Assert.NotNull(problem);
            Assert.Equal((int)HttpStatusCode.NotFound, problem.Status);
            Assert.Equal(ProblemTypes.ResourceNotFound, problem.Type);
            Assert.Equal("Not Found", problem.Title);
            Assert.Equal(expectedDetail, problem.Detail);
        }
    }

    [Fact]
    public void Free_grants_are_disabled_by_default_and_match_all_three_scope_parts()
    {
        ScopeContext scope = new() { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() };
        SecureNowFreePublicIpAssessmentOptions options = new() { AllowedScopes = [scope] };
        Assert.False(options.Allows(scope));

        options.Enabled = true;
        Assert.True(options.Allows(scope));
        Assert.False(options.Allows(new ScopeContext { TenantId = Guid.NewGuid(), WorkspaceId = scope.WorkspaceId, ProjectId = scope.ProjectId }));
        Assert.False(options.Allows(new ScopeContext { TenantId = scope.TenantId, WorkspaceId = Guid.NewGuid(), ProjectId = scope.ProjectId }));
        Assert.False(options.Allows(new ScopeContext { TenantId = scope.TenantId, WorkspaceId = scope.WorkspaceId, ProjectId = Guid.NewGuid() }));
        Assert.False(options.Allows(new ScopeContext()));
    }
}
